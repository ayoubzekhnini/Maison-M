namespace API.Helpers
{
    /// <summary>
    /// Validation des images envoyées par l'admin.
    /// On ne fait confiance NI au nom du fichier NI au Content-Type envoyés par le navigateur :
    /// le vrai format est déduit des premiers octets du fichier ("magic numbers").
    /// Un fichier .exe renommé en .jpg est donc refusé.
    /// </summary>
    public static class ImageFileValidator
    {
        public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 Mo par image
        public const int MaxImagesPerProduct = 8;
        public const long MaxRequestSizeBytes = MaxImagesPerProduct * MaxFileSizeBytes + 1024 * 1024; // + champs texte

        private static readonly (string Extension, byte[] Signature, int Offset)[] Signatures =
        [
            (".jpg",  [0xFF, 0xD8, 0xFF], 0),
            (".png",  [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 0),
            (".webp", "WEBP"u8.ToArray(), 8), // "RIFF" + taille (4 octets) + "WEBP"
        ];

        /// <summary>
        /// Renvoie l'extension réelle (".jpg", ".png", ".webp") si le fichier est valide,
        /// sinon un message d'erreur.
        /// </summary>
        public static async Task<(string? Extension, string? Error)> ValidateAsync(IFormFile file, CancellationToken ct)
        {
            if (file.Length == 0)
                return (null, $"Le fichier '{file.FileName}' est vide.");

            if (file.Length > MaxFileSizeBytes)
                return (null, $"Le fichier '{file.FileName}' dépasse {MaxFileSizeBytes / 1024 / 1024} Mo.");

            var header = new byte[16];
            await using (var stream = file.OpenReadStream())
            {
                var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
                if (read < 12) return (null, $"Le fichier '{file.FileName}' n'est pas une image valide.");
            }

            foreach (var (extension, signature, offset) in Signatures)
            {
                if (header.AsSpan(offset, signature.Length).SequenceEqual(signature))
                {
                    if (extension == ".webp" && !header.AsSpan(0, 4).SequenceEqual("RIFF"u8))
                        continue;
                    return (extension, null);
                }
            }

            return (null, $"Le fichier '{file.FileName}' n'est pas au format JPEG, PNG ou WebP.");
        }
    }
}
