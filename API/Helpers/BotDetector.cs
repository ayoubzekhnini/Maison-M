namespace API.Helpers
{
    /// <summary>Écarte les robots les plus courants des statistiques de visite.</summary>
    public static class BotDetector
    {
        private static readonly string[] Markers =
            ["bot", "crawl", "spider", "slurp", "headless", "preview", "lighthouse", "curl", "wget", "python", "facebookexternalhit", "monitor"];

        public static bool IsBot(string userAgent)
            => string.IsNullOrWhiteSpace(userAgent)
               || Markers.Any(m => userAgent.Contains(m, StringComparison.OrdinalIgnoreCase));
    }
}
