using System.Security.Cryptography;
using System.Text;

namespace API.Security
{
    /// <summary>
    /// Le seul compte du site : l'administrateur. Il n'existe PAS de table d'utilisateurs :
    /// l'identifiant et le hash du mot de passe viennent de la configuration (user-secrets en dev,
    /// variables d'environnement en prod). Voir SECURITY.md.
    /// </summary>
    public class AdminAuthOptions
    {
        public const string SectionName = "Admin";
        public const string PolicyName = "Admin";
        public const string RoleName = "Admin";
        public const string StampClaim = "pwd_stamp";

        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>
        /// Empreinte du hash courant, copiée dans le cookie de session. Si le mot de passe change,
        /// l'empreinte change et TOUTES les sessions ouvertes sont invalidées.
        /// </summary>
        public string SecurityStamp
        {
            get
            {
                var digest = SHA256.HashData(Encoding.UTF8.GetBytes(PasswordHash));
                return Convert.ToHexString(digest, 0, 16);
            }
        }
    }
}
