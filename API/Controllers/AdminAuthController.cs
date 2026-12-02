using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using API.Dtos;
using API.Errors;
using API.Helpers;
using API.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace API.Controllers
{
    /// <summary>
    /// Connexion de l'unique administrateur. Aucun visiteur n'a de compte : il n'existe ni
    /// inscription, ni "mot de passe oublié", ni liste d'utilisateurs à attaquer.
    /// </summary>
    [Route("api/admin")]
    public class AdminAuthController(IOptions<AdminAuthOptions> options, ILogger<AdminAuthController> logger)
        : BaseApiController
    {
        private readonly AdminAuthOptions _admin = options.Value;

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            // Le hash est TOUJOURS calculé, même si l'identifiant est faux : le temps de réponse
            // ne révèle pas si c'est l'identifiant ou le mot de passe qui est incorrect.
            var passwordOk = AdminPasswordHasher.Verify(dto.Password, _admin.PasswordHash);
            var emailOk = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(dto.Email.Trim().ToLowerInvariant()),
                Encoding.UTF8.GetBytes(_admin.Email.Trim().ToLowerInvariant()));

            if (!(passwordOk && emailOk))
            {
                logger.LogWarning("Échec de connexion admin depuis {Ip}", HttpContext.Connection.RemoteIpAddress);
                await Task.Delay(Random.Shared.Next(300, 700)); // ralentit encore la force brute
                return Unauthorized(new ApiResponse(401, "Identifiants incorrects."));
            }

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, _admin.Email),
                new Claim(ClaimTypes.Role, AdminAuthOptions.RoleName),
                new Claim(AdminAuthOptions.StampClaim, _admin.SecurityStamp)
            ], CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
            logger.LogInformation("Connexion admin réussie depuis {Ip}", HttpContext.Connection.RemoteIpAddress);

            return Ok(new { email = _admin.Email });
        }

        [HttpPost("logout")]
        [Authorize(Policy = AdminAuthOptions.PolicyName)]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }

        /// <summary>Sert à l'interface pour savoir si la session admin est encore valide.</summary>
        [HttpGet("me")]
        [Authorize(Policy = AdminAuthOptions.PolicyName)]
        public IActionResult Me() => Ok(new { email = User.Identity?.Name });
    }
}
