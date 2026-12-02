using System.Linq.Expressions;
using API.Dtos;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>Projections EF : on ne lit que les colonnes utiles, sans suivi des entités (AsNoTracking).</summary>
    public static class ProductQueries
    {
        private const int MaxFilterValues = 20;

        /// <summary>Carte de la liste (boutique) : image principale seulement.</summary>
        public static readonly Expression<Func<Product, ProductToReturnDto>> ToListItem = p => new ProductToReturnDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = string.Empty, // inutile dans une liste : on n'envoie pas jusqu'à 5000 caractères par produit
            Price = p.Price,
            DiscountPercentage = p.DiscountPercentage,
            DiscountStartsAt = p.DiscountStartsAt,
            DiscountEndsAt = p.DiscountEndsAt,
            Format = p.Format,
            VintedUrl = p.VintedUrl,
            IsSoldOut = p.IsSoldOut,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            PictureUrl = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder)
                .Select(i => "/" + i.Url).FirstOrDefault(),
            ProductType = p.ProductType.Name,
            ProductTypeSlug = p.ProductType.Slug,
            ProductTypeId = p.ProductTypeId,
            Categories = p.Categories.OrderBy(c => c.DisplayOrder)
                .Select(c => new RefDto { Id = c.Id, Name = c.Name, Slug = c.Slug }).ToList()
        };

        /// <summary>Fiche complète : description et galerie.</summary>
        public static readonly Expression<Func<Product, ProductToReturnDto>> ToDetail = p => new ProductToReturnDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Price = p.Price,
            DiscountPercentage = p.DiscountPercentage,
            DiscountStartsAt = p.DiscountStartsAt,
            DiscountEndsAt = p.DiscountEndsAt,
            Format = p.Format,
            VintedUrl = p.VintedUrl,
            IsSoldOut = p.IsSoldOut,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            PictureUrl = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder)
                .Select(i => "/" + i.Url).FirstOrDefault(),
            Images = p.Images.OrderBy(i => i.DisplayOrder).Select(i => new ProductImageDto
            {
                Id = i.Id,
                Url = "/" + i.Url,
                IsMain = i.IsMain,
                DisplayOrder = i.DisplayOrder
            }).ToList(),
            ProductType = p.ProductType.Name,
            ProductTypeSlug = p.ProductType.Slug,
            ProductTypeId = p.ProductTypeId,
            Categories = p.Categories.OrderBy(c => c.DisplayOrder)
                .Select(c => new RefDto { Id = c.Id, Name = c.Name, Slug = c.Slug }).ToList()
        };

        /// <summary>Recherche sur le nom : insensible à la casse, aux accents et au type d'apostrophe.</summary>
        public static IQueryable<Product> Search(this IQueryable<Product> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search)) return query;

            var term = search.Trim().Replace('’', '\'');
            if (term.Length > 100) term = term[..100];
            // % et _ sont des jokers de LIKE : on les traite comme des caractères ordinaires
            var pattern = "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

            return query.Where(p => EF.Functions.ILike(
                EF.Functions.Unaccent(p.Name.Replace("’", "'")), EF.Functions.Unaccent(pattern), "\\"));
        }

        /// <summary>Prix réellement affiché à cet instant, calculé par la base.</summary>
        public static Expression<Func<Product, decimal>> CurrentPrice(DateTime now) => p =>
            p.DiscountPercentage != null
            && (p.DiscountStartsAt == null || p.DiscountStartsAt <= now)
            && (p.DiscountEndsAt == null || p.DiscountEndsAt > now)
                ? Math.Round(p.Price * (1 - p.DiscountPercentage.Value / 100m), 2)
                : p.Price;

        public static IQueryable<Product> OnSale(this IQueryable<Product> query, DateTime now) => query.Where(p =>
            p.DiscountPercentage != null
            && (p.DiscountStartsAt == null || p.DiscountStartsAt <= now)
            && (p.DiscountEndsAt == null || p.DiscountEndsAt > now));

        /// <summary>
        /// Plusieurs valeurs d'un même filtre = "l'une OU l'autre" ; filtres différents = "et".
        /// </summary>
        public static IQueryable<Product> Filter(this IQueryable<Product> query, ProductFilterDto filter, DateTime now)
        {
            query = query.Search(filter.Search);

            var categories = Clean(filter.Category);
            if (categories.Length > 0) query = query.Where(p => p.Categories.Any(c => categories.Contains(c.Slug)));

            var types = Clean(filter.Type);
            if (types.Length > 0) query = query.Where(p => types.Contains(p.ProductType.Slug));

            var formats = Clean(filter.Format);
            if (formats.Length > 0) query = query.Where(p => p.Format != null && formats.Contains(p.Format));

            // Les bornes de prix portent sur le prix affiché, promotion comprise
            if (filter.MinPrice is >= 0 and var min) query = query.WherePrice(now, Expression.GreaterThanOrEqual, min);
            if (filter.MaxPrice is >= 0 and var max) query = query.WherePrice(now, Expression.LessThanOrEqual, max);
            if (filter.Available) query = query.Where(p => !p.IsSoldOut);
            if (filter.Promo) query = query.OnSale(now);

            return query;
        }

        public static IQueryable<Product> Sort(this IQueryable<Product> query, string? sort, DateTime now) => sort switch
        {
            "priceAsc" => query.OrderBy(CurrentPrice(now)).ThenBy(p => p.Id),
            "priceDesc" => query.OrderByDescending(CurrentPrice(now)).ThenBy(p => p.Id),
            "name" => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id) // nouveautés d'abord
        };

        private static IQueryable<Product> WherePrice(this IQueryable<Product> query, DateTime now,
            Func<Expression, Expression, BinaryExpression> compare, decimal bound)
        {
            var price = CurrentPrice(now);
            Expression<Func<decimal>> parameter = () => bound; // transmis comme paramètre SQL
            return query.Where(Expression.Lambda<Func<Product, bool>>(compare(price.Body, parameter.Body), price.Parameters));
        }

        private static string[] Clean(string[] values)
            => values.Where(v => !string.IsNullOrWhiteSpace(v) && v.Length <= 60).Distinct().Take(MaxFilterValues).ToArray();
    }
}
