using System.Text.Json;
using API.Errors;

namespace API.Middleware
{
    /// <summary>
    /// Dernier filet de sécurité : toute exception non gérée devient une réponse JSON propre.
    /// En production, aucun détail technique (message, stack trace) n'est envoyé au client.
    /// </summary>
    public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // Le client a fermé la page : rien à signaler
            }
            catch (BadHttpRequestException ex)
            {
                // Corps trop gros, requête mal formée… : erreur du client, pas du serveur
                await WriteAsync(context, ex.StatusCode, new ApiResponse(ex.StatusCode, "Requête invalide."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erreur non gérée sur {Method} {Path}", context.Request.Method, context.Request.Path);

                var message = env.IsDevelopment() ? ex.Message : null;
                await WriteAsync(context, StatusCodes.Status500InternalServerError,
                    new ApiResponse(StatusCodes.Status500InternalServerError, message));
            }
        }

        private static async Task WriteAsync(HttpContext context, int status, ApiResponse body)
        {
            if (context.Response.HasStarted) return;

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(body, body.GetType(), JsonOptions));
        }
    }
}
