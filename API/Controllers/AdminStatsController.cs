using API.Dtos;
using API.Security;
using Infrastructure.Data;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>Statistiques de fréquentation, réservées à l'administrateur.</summary>
    [Route("api/admin/stats")]
    [Authorize(Policy = AdminAuthOptions.PolicyName)]
    public class AdminStatsController(StoreContext db, TimeProvider clock) : BaseApiController
    {
        [HttpGet]
        public async Task<StatsDto> Get([FromQuery] int days = 30, CancellationToken ct = default)
        {
            days = Math.Clamp(days, 1, 365);
            var today = ShopCalendar.Today(clock);
            var from = today.AddDays(-(days - 1));

            var stats = await db.DailyStats.AsNoTracking().Where(s => s.Date >= from)
                .ToDictionaryAsync(s => s.Date, ct);

            // Tous les jours de la période, y compris ceux sans visite
            var daily = Enumerable.Range(0, days)
                .Select(offset => from.AddDays(offset))
                .Select(date => stats.TryGetValue(date, out var s)
                    ? new DayStatDto(date, s.Visitors, s.PageViews)
                    : new DayStatDto(date, 0, 0))
                .ToList();

            var views = db.ProductDailyViews.AsNoTracking().Where(v => v.Date >= from);
            var productViews = await views.SumAsync(v => (int?)v.Views, ct) ?? 0;

            var top = await views.GroupBy(v => v.ProductId)
                .Select(g => new { ProductId = g.Key, Views = g.Sum(v => v.Views) })
                .OrderByDescending(x => x.Views).ThenBy(x => x.ProductId)
                .Take(10)
                .ToListAsync(ct);

            var ids = top.Select(t => t.ProductId).ToList();
            var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    PictureUrl = p.Images.OrderByDescending(i => i.IsMain).ThenBy(i => i.DisplayOrder)
                        .Select(i => "/" + i.Url).FirstOrDefault()
                })
                .ToDictionaryAsync(p => p.Id, ct);

            var topProducts = top.Where(t => products.ContainsKey(t.ProductId))
                .Select(t => new TopProductDto(t.ProductId, products[t.ProductId].Name, products[t.ProductId].PictureUrl, t.Views))
                .ToList();

            return new StatsDto(daily[^1], days, daily.Sum(d => d.Visitors), daily.Sum(d => d.PageViews),
                productViews, daily, topProducts);
        }
    }
}
