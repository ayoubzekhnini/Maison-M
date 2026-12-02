using System.Security.Cryptography;
using System.Text;
using Core.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services
{
    /// <summary>
    /// Compteurs d'audience respectueux de la vie privée. Chaque écriture est une instruction SQL
    /// atomique et paramétrée : des visites simultanées ne peuvent ni se perdre ni créer de doublon.
    /// </summary>
    public class VisitTracker(StoreContext db, TimeProvider clock) : IVisitTracker
    {
        public async Task TrackAsync(string visitorIp, string userAgent, int? productId, CancellationToken ct)
        {
            var today = ShopCalendar.Today(clock);
            var salt = await GetSaltAsync(today, ct);
            var hash = Convert.ToHexString(HMACSHA256.HashData(salt, Encoding.UTF8.GetBytes($"{visitorIp}|{userAgent}")));

            // 1 si ce visiteur n'avait pas encore été compté aujourd'hui, 0 sinon
            var isNewVisitor = await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "VisitorHashes" ("Date", "Hash") VALUES ({today}, {hash}) ON CONFLICT DO NOTHING
                """, ct);

            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "DailyStats" ("Date", "Visitors", "PageViews") VALUES ({today}, {isNewVisitor}, 1)
                ON CONFLICT ("Date") DO UPDATE SET
                    "PageViews" = "DailyStats"."PageViews" + 1,
                    "Visitors" = "DailyStats"."Visitors" + excluded."Visitors"
                """, ct);

            if (productId is not { } id) return;

            // Seuls les produits réellement visibles sont comptés (un identifiant inventé est ignoré)
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "ProductDailyViews" ("ProductId", "Date", "Views")
                SELECT "Id", {today}, 1 FROM "Products" WHERE "Id" = {id} AND "IsActive"
                ON CONFLICT ("ProductId", "Date") DO UPDATE SET "Views" = "ProductDailyViews"."Views" + 1
                """, ct);
        }

        private async Task<byte[]> GetSaltAsync(DateOnly today, CancellationToken ct)
        {
            var salt = await db.DailySalts.AsNoTracking().Where(s => s.Date == today).Select(s => s.Salt).FirstOrDefaultAsync(ct);
            if (salt is not null) return salt;

            // Première visite du jour : on efface les empreintes et le sel des jours passés
            await db.VisitorHashes.Where(v => v.Date < today).ExecuteDeleteAsync(ct);
            await db.DailySalts.Where(s => s.Date < today).ExecuteDeleteAsync(ct);

            var newSalt = RandomNumberGenerator.GetBytes(32);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO "DailySalts" ("Date", "Salt") VALUES ({today}, {newSalt}) ON CONFLICT DO NOTHING
                """, ct);

            return await db.DailySalts.AsNoTracking().Where(s => s.Date == today).Select(s => s.Salt).FirstAsync(ct);
        }
    }

    /// <summary>La "journée" de la boutique suit l'heure française.</summary>
    public static class ShopCalendar
    {
        private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

        public static DateOnly Today(TimeProvider clock)
            => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);
    }
}
