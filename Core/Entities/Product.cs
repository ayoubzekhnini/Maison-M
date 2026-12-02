namespace Core.Entities
{
    /// <summary>
    /// Un produit présenté dans la vitrine. La vente se fait sur Vinted :
    /// le site n'a ni panier, ni stock, ni paiement.
    /// </summary>
    public class Product : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        /// <summary>Prix affiché (à garder aligné avec l'annonce Vinted).</summary>
        public decimal Price { get; set; }

        /// <summary>Contenance ou format affiché et filtrable, ex : "60 ml", "100 g" (facultatif).</summary>
        public string? Format { get; set; }

        /// <summary>Lien vers l'annonce Vinted du produit (facultatif : sinon, lien vers le profil).</summary>
        public string? VintedUrl { get; set; }

        /// <summary>Produit vendu / épuisé : toujours visible, mais marqué comme tel.</summary>
        public bool IsSoldOut { get; set; }

        /// <summary>Un produit inactif n'apparaît plus dans la boutique (sans être supprimé).</summary>
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // ---------- Promotion ----------

        /// <summary>Réduction en pourcentage (1 à 90). Null = pas de promotion.</summary>
        public decimal? DiscountPercentage { get; set; }

        /// <summary>Début de la promotion (UTC). Null = dès maintenant.</summary>
        public DateTime? DiscountStartsAt { get; set; }

        /// <summary>Fin de la promotion (UTC, exclue). Null = sans fin.</summary>
        public DateTime? DiscountEndsAt { get; set; }

        public ProductType ProductType { get; set; } = null!;
        public int ProductTypeId { get; set; }

        /// <summary>Catégories du produit (au moins une).</summary>
        public ICollection<ProductCategory> Categories { get; set; } = new List<ProductCategory>();

        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

        /// <summary>Image principale : celle marquée IsMain, sinon la première de la galerie.</summary>
        public ProductImage? GetMainImage() =>
            Images.FirstOrDefault(i => i.IsMain)
            ?? Images.OrderBy(i => i.DisplayOrder).FirstOrDefault();

        /// <summary>Ajoute une image en fin de galerie ; la première ajoutée devient principale.</summary>
        public ProductImage AddImage(string url, bool isMain = false)
        {
            if (isMain || Images.Count == 0)
            {
                foreach (var img in Images) img.IsMain = false;
                isMain = true;
            }

            var image = new ProductImage
            {
                Url = url,
                IsMain = isMain,
                DisplayOrder = Images.Count == 0 ? 0 : Images.Max(i => i.DisplayOrder) + 1
            };
            Images.Add(image);
            return image;
        }

        /// <summary>Définit l'image principale (une seule à la fois).</summary>
        public void SetMainImage(int imageId)
        {
            foreach (var img in Images) img.IsMain = img.Id == imageId;
        }

        /// <summary>Réordonne la galerie selon la liste d'identifiants fournie (qui doit les contenir tous).</summary>
        public bool ReorderImages(IReadOnlyList<int> orderedImageIds)
        {
            if (orderedImageIds.Count != Images.Count
                || orderedImageIds.Distinct().Count() != Images.Count
                || orderedImageIds.Any(id => Images.All(i => i.Id != id)))
                return false;

            for (var i = 0; i < orderedImageIds.Count; i++)
                Images.First(img => img.Id == orderedImageIds[i]).DisplayOrder = i;
            return true;
        }
    }
}
