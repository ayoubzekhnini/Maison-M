using System.Globalization;
using API.Dtos;
using API.Errors;
using API.Helpers;
using Core.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>
    /// Catalogue PUBLIC en lecture seule : seuls les produits actifs sont visibles.
    /// Réponses mises en cache 60 s (vidées dès que l'admin modifie le catalogue).
    /// </summary>
    [OutputCache(PolicyName = CachePolicies.Catalog)]
    public class ProductsController(StoreContext db, TimeProvider clock) : BaseApiController
    {
        private const int MaxPageSize = 50;
        private const int UniverseSize = 3;

        private IQueryable<Product> Visible => db.Products.AsNoTracking().Where(p => p.IsActive);

        private DateTime Now => clock.GetUtcNow().UtcDateTime;

        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductToReturnDto>>> GetProducts(
            [FromQuery] ProductFilterDto filter, CancellationToken ct)
        {
            var pageIndex = Math.Clamp(filter.PageIndex, 1, 10_000);
            var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);

            var now = Now;
            var query = Visible.Filter(filter, now);

            var count = await query.CountAsync(ct);
            var data = await query.Sort(filter.Sort, now)
                .Skip((pageIndex - 1) * pageSize).Take(pageSize)
                .Select(ProductQueries.ToListItem)
                .AsSplitQuery()
                .ToListAsync(ct);

            data.ForEach(d => d.ForVisitors(now));
            return new PagedResult<ProductToReturnDto>(pageIndex, pageSize, count, data);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductToReturnDto>> GetProduct(int id, CancellationToken ct)
        {
            var product = await Visible.Where(p => p.Id == id)
                .Select(ProductQueries.ToDetail)
                .AsSplitQuery()
                .FirstOrDefaultAsync(ct);

            return product is null ? NotFound(new ApiResponse(404)) : product.ForVisitors(Now);
        }

        /// <summary>Valeurs disponibles pour les filtres de la boutique.</summary>
        [HttpGet("filters")]
        public async Task<FiltersDto> GetFilters(CancellationToken ct)
        {
            var categories = await db.ProductCategories.AsNoTracking().OrderBy(c => c.DisplayOrder)
                .Select(c => new FacetOption(c.Slug, c.Name, c.Products.Count(p => p.IsActive)))
                .ToListAsync(ct);

            var types = (await db.ProductTypes.AsNoTracking()
                    .Select(t => new { t.Slug, t.Name, Count = db.Products.Count(p => p.IsActive && p.ProductTypeId == t.Id) })
                    .Where(t => t.Count > 0)
                    .ToListAsync(ct))
                .OrderBy(t => t.Name)
                .Select(t => new FacetOption(t.Slug, t.Name, t.Count))
                .ToList();

            var formats = (await Visible.Where(p => p.Format != null)
                    .GroupBy(p => p.Format!)
                    .Select(g => new { Format = g.Key, Count = g.Count() })
                    .ToListAsync(ct))
                .OrderBy(f => UnitOf(f.Format)).ThenBy(f => QuantityOf(f.Format)).ThenBy(f => f.Format)
                .Select(f => new FacetOption(f.Format, f.Format, f.Count))
                .ToList();

            var now = Now;
            var prices = Visible.Select(ProductQueries.CurrentPrice(now));
            var min = await prices.MinAsync(price => (decimal?)price, ct) ?? 0;
            var max = await prices.MaxAsync(price => (decimal?)price, ct) ?? 0;
            var promoCount = await Visible.OnSale(now).CountAsync(ct);

            return new FiltersDto(categories, types, formats, min, max, promoCount);
        }

        /// <summary>"Nos univers" de l'accueil : quelques produits réels par catégorie, plus les coffrets.</summary>
        [HttpGet("universes")]
        public async Task<UniversesDto> GetUniverses(CancellationToken ct)
        {
            var categories = await db.ProductCategories.AsNoTracking().OrderBy(c => c.DisplayOrder)
                .Select(c => new
                {
                    c.Slug,
                    c.Name,
                    Count = c.Products.Count(p => p.IsActive),
                    Products = c.Products.Where(p => p.IsActive)
                        .OrderBy(p => p.IsSoldOut).ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                        .Take(UniverseSize)
                        .Select(p => new Thumbnail(p.Id, p.Name,
                            p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder)
                                .Select(i => "/" + i.Url).FirstOrDefault(),
                            p.DiscountPercentage, p.DiscountStartsAt, p.DiscountEndsAt))
                        .ToList()
                })
                .AsSplitQuery()
                .ToListAsync(ct);

            var bundlesQuery = Visible.Where(p => p.ProductType.Slug == ProductType.BundleSlug);
            var bundleCount = await bundlesQuery.CountAsync(ct);
            var now = Now;
            UniverseDto? bundles = null;
            if (bundleCount > 0)
            {
                var products = await bundlesQuery
                    .OrderBy(p => p.IsSoldOut).ThenByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                    .Take(UniverseSize)
                    .Select(p => new Thumbnail(p.Id, p.Name,
                        p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder)
                            .Select(i => "/" + i.Url).FirstOrDefault(),
                        p.DiscountPercentage, p.DiscountStartsAt, p.DiscountEndsAt))
                    .ToListAsync(ct);
                bundles = new UniverseDto(ProductType.BundleSlug, "Coffrets", bundleCount,
                    products.Select(t => t.ToDto(now)).ToList());
            }

            return new UniversesDto(
                categories.Where(c => c.Count > 0)
                    .Select(c => new UniverseDto(c.Slug, c.Name, c.Count, c.Products.Select(t => t.ToDto(now)).ToList()))
                    .ToList(),
                bundles);
        }

        /// <summary>Colonnes lues pour une vignette de l'accueil.</summary>
        private sealed record Thumbnail(int Id, string Name, string? PictureUrl,
            decimal? Discount, DateTime? StartsAt, DateTime? EndsAt)
        {
            public UniverseProductDto ToDto(DateTime now) => new(Id, Name, PictureUrl,
                Pricing.IsDiscountActive(Discount, StartsAt, EndsAt, now) ? Discount : null);
        }

        [HttpGet("categories")]
        public async Task<IReadOnlyList<RefDto>> GetCategories(CancellationToken ct)
            => await db.ProductCategories.AsNoTracking().OrderBy(c => c.DisplayOrder)
                .Select(c => new RefDto { Id = c.Id, Name = c.Name, Slug = c.Slug }).ToListAsync(ct);

        [HttpGet("types")]
        public async Task<IReadOnlyList<RefDto>> GetTypes(CancellationToken ct)
            => await db.ProductTypes.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new RefDto { Id = t.Id, Name = t.Name, Slug = t.Slug }).ToListAsync(ct);

        // Tri naturel des contenances : par unité puis par valeur (60 ml avant 100 ml)
        private static string UnitOf(string format) => format.Split(' ').Last();

        private static decimal QuantityOf(string format)
            => decimal.TryParse(format.Split(' ')[0].Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}
