using API.Errors;

namespace API.Middleware
{
    /// <summary>
    /// Protection CSRF en profondeur, en plus du cookie SameSite=Strict : toute requête qui MODIFIE
    /// des données doit porter l'en-tête "X-Requested-With". Un site tiers ne peut pas l'ajouter
    /// à une requête cross-origin (le navigateur exigerait un CORS que l'API n'autorise pas).
    /// </summary>
    public class CsrfGuardMiddleware(RequestDelegate next)
    {
        public const string HeaderName = "X-Requested-With";

        public async Task InvokeAsync(HttpContext context)
        {
            var method = context.Request.Method;
            var isSafe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

            if (!isSafe && context.Request.Path.StartsWithSegments("/api")
                && !context.Request.Headers.ContainsKey(HeaderName))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new ApiResponse(400, "Requête refusée."));
                return;
            }

            await next(context);
        }
    }
}
