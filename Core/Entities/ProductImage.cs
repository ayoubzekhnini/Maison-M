namespace Core.Entities
{
    /// <summary>Une image d'un produit ; une seule est l'image principale (IsMain).</summary>
    public class ProductImage : BaseEntity
    {
        /// <summary>Chemin relatif à la racine du site, ex : "images/products/uploads/3f2a….jpg".</summary>
        public string Url { get; set; } = string.Empty;

        public bool IsMain { get; set; }

        /// <summary>Ordre d'affichage dans la galerie (0 = première).</summary>
        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
    }
}
