namespace Infrastructure.Data.SeedData
{
    /// <summary>
    /// Format d'un produit dans products.json : le type et la catégorie
    /// sont référencés par leur nom, résolus en Id au moment du seed.
    /// </summary>
    public class ProductSeedDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? PictureUrl { get; set; }
        public string ProductTypeName { get; set; } = string.Empty;
        public List<string> ProductCategoryNames { get; set; } = [];
        public string? Format { get; set; }
    }
}
