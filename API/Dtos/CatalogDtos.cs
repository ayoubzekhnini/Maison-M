namespace API.Dtos
{
    /// <summary>Paramètres de la boutique. Les listes se répètent dans l'URL : ?category=corps&amp;category=visage.</summary>
    public class ProductFilterDto
    {
        public string? Search { get; set; }
        public string[] Category { get; set; } = [];
        public string[] Type { get; set; } = [];
        public string[] Format { get; set; } = [];
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        /// <summary>Vrai : masquer les produits épuisés.</summary>
        public bool Available { get; set; }
        /// <summary>Vrai : uniquement les produits en promotion en ce moment.</summary>
        public bool Promo { get; set; }
        public string? Sort { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }

    // Valeurs proposées par les filtres, avec le nombre de produits visibles
    public record FacetOption(string Value, string Label, int Count);

    public record FiltersDto(
        IReadOnlyList<FacetOption> Categories,
        IReadOnlyList<FacetOption> Types,
        IReadOnlyList<FacetOption> Formats,
        decimal MinPrice,
        decimal MaxPrice,
        int PromoCount);

    // Section "Nos univers" de l'accueil
    /// <summary>DiscountPercentage n'est renseigné que si la promotion est en cours.</summary>
    public record UniverseProductDto(int Id, string Name, string? PictureUrl, decimal? DiscountPercentage);

    public record UniverseDto(string Slug, string Name, int Count, IReadOnlyList<UniverseProductDto> Products);

    public record UniversesDto(IReadOnlyList<UniverseDto> Categories, UniverseDto? Bundles);

    // Statistiques
    public record PageViewDto(int? ProductId);

    public record DayStatDto(DateOnly Date, int Visitors, int PageViews);

    public record TopProductDto(int Id, string Name, string? PictureUrl, int Views);

    public record StatsDto(
        DayStatDto Today,
        int PeriodDays,
        int Visitors,
        int PageViews,
        int ProductViews,
        IReadOnlyList<DayStatDto> Daily,
        IReadOnlyList<TopProductDto> TopProducts);
}
