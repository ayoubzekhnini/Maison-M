namespace Core.Entities
{
    /// <summary>
    /// Zone d'utilisation d'un soin (Corps, Cheveux, Visage, Maquillage).
    /// Un produit peut appartenir à plusieurs catégories.
    /// </summary>
    public class ProductCategory : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>Identifiant stable utilisé dans les URL (ex : /shop?category=visage).</summary>
        public string Slug { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
