namespace Core.Interfaces
{
    /// <summary>
    /// Stockage des fichiers images. Le reste de l'application ne sait pas OÙ sont stockées
    /// les images : aujourd'hui sur le disque (wwwroot), demain sur Azure Blob / S3 / Cloudinary
    /// en changeant seulement l'implémentation enregistrée dans l'injection de dépendances.
    /// </summary>
    public interface IImageStorageService
    {
        /// <summary>Enregistre l'image et renvoie son URL relative (ex : "images/products/abc.webp").</summary>
        Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default);

        /// <summary>Supprime l'image. Ne lève pas d'erreur si elle n'existe plus.</summary>
        Task DeleteAsync(string relativeUrl, CancellationToken cancellationToken = default);
    }
}
