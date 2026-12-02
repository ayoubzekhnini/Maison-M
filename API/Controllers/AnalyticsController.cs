using API.Dtos;
using API.Helpers;
using Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers
{
    /// <summary>
    /// Mesure d'audience anonyme (sans cookie). Ne sont pas comptés : l'administrateur connecté,
    /// les robots et les visiteurs qui demandent à ne pas être suivis (DNT / Global Privacy Control).
    /// </summary>
    public class AnalyticsController(IVisitTracker tracker, ILogger<AnalyticsController> logger) : BaseApiController
    {
        [HttpPost("view")]
        [EnableRateLimiting(RateLimitPolicies.Analytics)]
        public async Task<IActionResult> TrackView(PageViewDto dto, CancellationToken ct)
        {
            var headers = Request.Headers;
            var userAgent = headers.UserAgent.ToString();

            if (User.Identity?.IsAuthenticated == true
                || headers["DNT"] == "1" || headers["Sec-GPC"] == "1"
                || BotDetector.IsBot(userAgent))
            {
                return NoContent();
            }

            try
            {
                await tracker.TrackAsync(HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    userAgent, dto.ProductId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Une statistique ne doit jamais gêner la visite
                logger.LogWarning(ex, "Comptage de visite impossible");
            }

            return NoContent();
        }
    }
}
