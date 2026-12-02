namespace Core.Interfaces
{
    public interface IVisitTracker
    {
        /// <summary>Compte une page vue (et la fiche produit consultée, le cas échéant).</summary>
        Task TrackAsync(string visitorIp, string userAgent, int? productId, CancellationToken ct);
    }
}
