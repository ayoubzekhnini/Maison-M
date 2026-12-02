namespace API.Helpers
{
    public static class CachePolicies
    {
        /// <summary>Catalogue public (liste, fiches, catégories) : cache serveur, vidé à chaque modification admin.</summary>
        public const string Catalog = "catalog";
    }

    public static class RateLimitPolicies
    {
        /// <summary>Tentatives de connexion admin : très limitées (anti force brute).</summary>
        public const string Login = "login";

        /// <summary>Comptage des visites : borne le gonflement artificiel des statistiques.</summary>
        public const string Analytics = "analytics";
    }
}
