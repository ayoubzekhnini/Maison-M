using System.Security.Cryptography;

namespace API.Security
{
    /// <summary>
    /// Hachage du mot de passe admin : PBKDF2-SHA512, sel aléatoire, 210 000 itérations (recommandation OWASP).
    /// Format stocké : "v1.{itérations}.{sel base64}.{hash base64}".
    /// Seul le hash est conservé en configuration : le mot de passe en clair n'existe nulle part.
    /// </summary>
    public static class AdminPasswordHasher
    {
        private const int Iterations = 210_000;
        private const int SaltSize = 16;
        private const int HashSize = 64;
        private const string Version = "v1";

        public static string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, HashSize);
            return $"{Version}.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        /// <summary>Le format du hash configuré est-il lisible ? (vérifié au démarrage)</summary>
        public static bool IsWellFormed(string? stored) => TryParse(stored, out _, out _, out _);

        /// <summary>Comparaison en temps constant ; renvoie false (sans exception) si le hash est mal formé.</summary>
        public static bool Verify(string password, string? stored)
        {
            if (!TryParse(stored, out var iterations, out var salt, out var expected)) return false;

            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        private static bool TryParse(string? stored, out int iterations, out byte[] salt, out byte[] hash)
        {
            iterations = 0;
            salt = [];
            hash = [];

            var parts = stored?.Split('.');
            if (parts is not [Version, var iter, var saltB64, var hashB64]) return false;
            if (!int.TryParse(iter, out iterations) || iterations is < 100_000 or > 5_000_000) return false;

            try
            {
                salt = Convert.FromBase64String(saltB64);
                hash = Convert.FromBase64String(hashB64);
            }
            catch (FormatException)
            {
                return false;
            }

            return salt.Length >= 16 && hash.Length >= 32;
        }
    }
}
