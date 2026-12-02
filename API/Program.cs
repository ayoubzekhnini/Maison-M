using System.Threading.RateLimiting;
using API.Errors;
using API.Helpers;
using API.Middleware;
using API.Security;
using Core.Interfaces;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

// Culture invariante : "39.90" est lu pareil sur un PC en français (virgule) et sur un serveur Linux / Docker.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

// ==========================================================================
// Outil en ligne de commande : génère le hash du mot de passe admin.
//   dotnet run --project API -- hash-password
// Le mot de passe n'est jamais écrit sur disque ni dans l'historique du terminal.
// ==========================================================================
if (args.Length > 0 && args[0] == "hash-password")
{
    return HashPasswordTool.Run();
}

var builder = WebApplication.CreateBuilder(args);
var isDevelopment = builder.Environment.IsDevelopment();

// ==========================================================================
// Configuration obligatoire. Les secrets ne sont JAMAIS dans appsettings.json :
//  - en dev  : dotnet user-secrets (voir SECURITY.md)
//  - en prod : variables d'environnement (ConnectionStrings__MaisonMVintedConnection, Admin__Email, ...)
// ==========================================================================

string RequireSetting(string key) =>
    builder.Configuration[key] is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Configuration manquante : '{key}'. Voir SECURITY.md.");

var dbConnection = RequireSetting("ConnectionStrings:MaisonMVintedConnection");
RequireSetting($"{AdminAuthOptions.SectionName}:Email");
if (!AdminPasswordHasher.IsWellFormed(RequireSetting($"{AdminAuthOptions.SectionName}:PasswordHash")))
    throw new InvalidOperationException(
        "Admin:PasswordHash est invalide. Générez-le avec : dotnet run --project API -- hash-password");

builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    // 1 Mo par défaut : seules les actions d'envoi d'images relèvent cette limite ([RequestSizeLimit])
    o.Limits.MaxRequestBodySize = 1 * 1024 * 1024;
});

// ==========================================================================
// Services
// ==========================================================================

builder.Services.AddControllers();

// Réponse d'erreur de validation uniforme : { statusCode, message, errors: [ ... ] }
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new ApiValidationErrorResponse
    {
        Errors = context.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valeur invalide." : e.ErrorMessage)
            .ToArray()
    });
});

builder.Services.AddDbContext<StoreContext>(options => options.UseNpgsql(dbConnection,
    // Nouvelle tentative automatique en cas de coupure passagère (base managée, redémarrage…)
    npgsql => npgsql.EnableRetryOnFailure()));

builder.Services.Configure<AdminAuthOptions>(builder.Configuration.GetSection(AdminAuthOptions.SectionName));

// Images produits : stockées dans wwwroot (servies par UseStaticFiles)
builder.Services.Configure<ImageStorageOptions>(options =>
{
    builder.Configuration.GetSection(ImageStorageOptions.SectionName).Bind(options);
    options.RootPath = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
});
builder.Services.AddScoped<IImageStorageService, LocalImageStorageService>();

// Statistiques de visite anonymes
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IVisitTracker, VisitTracker>();

// Clés qui chiffrent le cookie de session. En conteneur, les mettre sur un volume
// (DataProtection__KeysPath) : sinon l'admin est déconnecté à chaque redémarrage.
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("MaisonM")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// Derrière nginx : récupérer la vraie IP du visiteur (limites de requêtes) et le schéma https.
// L'API ne doit être joignable QUE par le conteneur nginx (jamais publiée directement sur Internet).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

// ---------- Authentification : un seul administrateur, cookie de session ----------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Le préfixe __Host- interdit à un sous-domaine d'écraser le cookie (exige HTTPS : donc prod seulement)
        options.Cookie.Name = isDevelopment ? "MaisonM.Admin" : "__Host-MaisonM.Admin";
        options.Cookie.HttpOnly = true;                      // illisible depuis JavaScript (anti-XSS)
        options.Cookie.SameSite = SameSiteMode.Strict;       // jamais envoyé depuis un autre site (anti-CSRF)
        options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = TimeSpan.FromHours(4);
        options.SlidingExpiration = true;

        // Une API répond 401 / 403, elle ne redirige pas vers une page de connexion
        options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };

        // Changer le mot de passe (donc le hash) déconnecte immédiatement toutes les sessions ouvertes
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var admin = ctx.HttpContext.RequestServices.GetRequiredService<IOptions<AdminAuthOptions>>().Value;
            if (ctx.Principal?.FindFirst(AdminAuthOptions.StampClaim)?.Value != admin.SecurityStamp)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync();
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AdminAuthOptions.PolicyName, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AdminAuthOptions.RoleName));

// ---------- Limites de requêtes (par IP) ----------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Garde-fou général contre le scraping et les rafales
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 300,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Connexion admin : 5 essais toutes les 15 minutes par IP
    options.AddPolicy(RateLimitPolicies.Login, ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0
        }));

    // Statistiques : 60 pages comptées par minute et par IP
    options.AddPolicy(RateLimitPolicies.Analytics, ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    static string ClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
});

// ---------- Cache des réponses publiques ----------
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy(CachePolicies.Catalog, policy => policy
        .Expire(TimeSpan.FromSeconds(60))
        .SetVaryByQuery("*")
        .Tag(CachePolicies.Catalog));
});

// ==========================================================================
// Build + migration de la base
// En cas d'échec, l'application s'arrête : on ne démarre pas sur une base cassée.
// ==========================================================================

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var csb = new Npgsql.NpgsqlConnectionStringBuilder(dbConnection);
    // Serveur et base uniquement : jamais le mot de passe
    logger.LogInformation("Base de données : serveur '{Server}', base '{Database}' (environnement {Env})",
        csb.Host, csb.Database, app.Environment.EnvironmentName);

    try
    {
        var context = scope.ServiceProvider.GetRequiredService<StoreContext>();
        await context.Database.MigrateAsync();
        await StoreContextSeed.SeedAsync(context, logger);
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Échec de la migration ou du seed de la base de données");
        throw;
    }
}

// ==========================================================================
// Pipeline (l'ordre compte)
// ==========================================================================

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (isDevelopment)
{
    app.UseHttpsRedirection();
}
else
{
    app.UseHsts(); // la redirection http -> https est faite par le serveur frontal
}

// Images : noms de fichiers uniques (GUID) -> cache navigateur long
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (!isDevelopment)
            ctx.Context.Response.Headers.CacheControl = "public,max-age=2592000"; // 30 jours
    }
});

app.UseRateLimiter();
app.UseMiddleware<CsrfGuardMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();

app.MapControllers();

// Sonde de santé pour l'hébergeur / la supervision (ne révèle rien d'autre que "ok")
app.MapGet("/health", async (StoreContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Text("ok") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

app.Run();
return 0;

// ==========================================================================

static class HashPasswordTool
{
    public static int Run()
    {
        Console.Write("Mot de passe admin (12 caractères minimum, saisie masquée) : ");
        var password = ReadHidden();
        Console.Write("Confirmez le mot de passe : ");
        var confirmation = ReadHidden();

        if (password != confirmation)
        {
            Console.Error.WriteLine("Les deux saisies sont différentes.");
            return 1;
        }
        if (password.Length < 12)
        {
            Console.Error.WriteLine("Mot de passe trop court : 12 caractères minimum (idéalement une phrase de passe longue).");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("Hash à enregistrer dans Admin:PasswordHash :");
        Console.WriteLine(AdminPasswordHasher.Hash(password));
        return 0;
    }

    private static string ReadHidden()
    {
        // Entrée redirigée (script, tests) : pas de saisie masquée possible
        if (Console.IsInputRedirected) return Console.ReadLine() ?? string.Empty;

        var buffer = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return buffer.ToString(); }
            if (key.Key == ConsoleKey.Backspace) { if (buffer.Length > 0) buffer.Length--; continue; }
            if (!char.IsControl(key.KeyChar)) buffer.Append(key.KeyChar);
        }
    }
}
