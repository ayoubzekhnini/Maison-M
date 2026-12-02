namespace Core.Entities
{
    /// <summary>Règles de promotion, écrites à un seul endroit.</summary>
    public static class Pricing
    {
        public const decimal MinDiscount = 1;
        public const decimal MaxDiscount = 90;

        /// <summary>La promotion s'applique-t-elle à cet instant ? (début inclus, fin exclue)</summary>
        public static bool IsDiscountActive(decimal? percentage, DateTime? startsAt, DateTime? endsAt, DateTime nowUtc) =>
            percentage is > 0
            && (startsAt == null || startsAt <= nowUtc)
            && (endsAt == null || nowUtc < endsAt);

        /// <summary>Prix remisé, arrondi au centime.</summary>
        public static decimal Discounted(decimal price, decimal percentage) =>
            Math.Round(price * (1 - percentage / 100m), 2, MidpointRounding.AwayFromZero);
    }
}
