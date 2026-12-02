namespace Core.Entities
{
    /// <summary>Nature du produit (Huile, Savon, Poudre, Coffret…) : un seul type par produit.</summary>
    public class ProductType : BaseEntity
    {
        /// <summary>Les coffrets sont un TYPE (et non une catégorie) : ils gardent leurs zones d'utilisation.</summary>
        public const string BundleSlug = "coffret";

        public string Name { get; set; } = string.Empty;

        /// <summary>Identifiant stable utilisé dans les URL (ex : /shop?type=coffret).</summary>
        public string Slug { get; set; } = string.Empty;
    }
}
