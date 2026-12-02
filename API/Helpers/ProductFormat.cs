using System.Text.RegularExpressions;

namespace API.Helpers
{
    /// <summary>Harmonise les contenances pour éviter les doublons de filtre ("60ML", "60  ml" => "60 ml").</summary>
    public static partial class ProductFormat
    {
        public static string? Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var text = Spaces().Replace(value.Trim(), " ");
            var match = Quantity().Match(text);
            return match.Success
                ? $"{match.Groups[1].Value} {match.Groups[2].Value.ToLowerInvariant()}"
                : text;
        }

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();

        [GeneratedRegex(@"^(\d+(?:[.,]\d+)?) ?(ml|cl|l|mg|g|kg)$", RegexOptions.IgnoreCase)]
        private static partial Regex Quantity();
    }
}
