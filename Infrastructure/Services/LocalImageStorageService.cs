using Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services
{
    public class ImageStorageOptions
    {
        public const string SectionName = "ImageStorage";

        /// <summary>Dossier physique racine servi en statique (wwwroot). Renseigné au démarrage.</summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>Sous-dossier des images produits, relatif à RootPath.</summary>
        public string ProductsFolder { get; set; } = "images/products/uploads";
    }

    /// <summary>
    /// Stocke les images sur le disque du serveur, dans wwwroot (servies par UseStaticFiles).
    /// Le nom de fichier est TOUJOURS généré (GUID) : on n'utilise jamais le nom envoyé
    /// par le client (risque de "path traversal" du type "../../appsettings.json").
    /// </summary>
    public class LocalImageStorageService(
        IOptions<ImageStorageOptions> options,
        ILogger<LocalImageStorageService> logger) : IImageStorageService
    {
        private readonly ImageStorageOptions _options = options.Value;

        public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
        {
            var folder = Path.Combine(_options.RootPath, _options.ProductsFolder);
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullPath = Path.Combine(folder, fileName);

            await using (var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await content.CopyToAsync(file, cancellationToken);
            }

            return $"{_options.ProductsFolder.TrimEnd('/')}/{fileName}";
        }

        public Task DeleteAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return Task.CompletedTask;

            // Sécurité : on ne supprime que dans le dossier des uploads, jamais ailleurs
            // (les images d'origine du seed, ou tout chemin manipulé, sont ignorés).
            var uploadsRoot = Path.GetFullPath(Path.Combine(_options.RootPath, _options.ProductsFolder));
            var fullPath = Path.GetFullPath(Path.Combine(_options.RootPath, relativeUrl));

            if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogInformation("Image hors du dossier d'uploads conservée sur le disque : {Url}", relativeUrl);
                return Task.CompletedTask;
            }

            try
            {
                if (File.Exists(fullPath)) File.Delete(fullPath);
            }
            catch (IOException ex)
            {
                // Un fichier orphelin n'est pas bloquant : on journalise sans faire échouer la requête
                logger.LogWarning(ex, "Impossible de supprimer l'image {Url}", relativeUrl);
            }

            return Task.CompletedTask;
        }
    }
}
