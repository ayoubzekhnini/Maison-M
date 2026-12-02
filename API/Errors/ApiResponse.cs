namespace API.Errors
{
    public class ApiResponse(int statusCode, string? message = null)
    {
        public int StatusCode { get; set; } = statusCode;
        public string? Message { get; set; } = message ?? DefaultMessage(statusCode);

        private static string? DefaultMessage(int statusCode) => statusCode switch
        {
            400 => "Requête invalide.",
            401 => "Authentification requise.",
            403 => "Accès refusé.",
            404 => "Ressource introuvable.",
            409 => "Conflit avec l'état actuel de la ressource.",
            429 => "Trop de requêtes, réessayez plus tard.",
            500 => "Une erreur est survenue sur le serveur.",
            _ => null
        };
    }
}
