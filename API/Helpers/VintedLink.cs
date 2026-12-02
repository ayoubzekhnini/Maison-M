namespace API.Helpers
{
    /// <summary>
    /// Un lien Vinted saisi par l'admin est affiché comme bouton public : on n'accepte donc
    /// que du https vers vinted.fr (jamais "javascript:", "data:" ni un autre domaine).
    /// </summary>
    public static class VintedLink
    {
        public static bool IsValid(string? value)
        {
            if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)) return false;

            return uri.Scheme == Uri.UriSchemeHttps
                   && string.IsNullOrEmpty(uri.UserInfo)
                   && (uri.Host.Equals("vinted.fr", StringComparison.OrdinalIgnoreCase)
                       || uri.Host.EndsWith(".vinted.fr", StringComparison.OrdinalIgnoreCase));
        }
    }
}
