using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Data
{
    public class StoreContext(DbContextOptions<StoreContext> options) : DbContext(options)
    {
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductImage> ProductImages => Set<ProductImage>();
        public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
        public DbSet<ProductType> ProductTypes => Set<ProductType>();
        public DbSet<DailyStat> DailyStats => Set<DailyStat>();
        public DbSet<ProductDailyView> ProductDailyViews => Set<ProductDailyView>();
        public DbSet<VisitorHash> VisitorHashes => Set<VisitorHash>();
        public DbSet<DailySalt> DailySalts => Set<DailySalt>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Recherche insensible aux accents : "creme" trouve "Crème"
            modelBuilder.HasPostgresExtension("unaccent");
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(StoreContext).Assembly);

            // Toutes les dates sont en UTC : PostgreSQL (timestamptz) refuse les dates sans fuseau.
            var utcConverter = new ValueConverter<DateTime, DateTime>(
                v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            foreach (var property in modelBuilder.Model.GetEntityTypes()
                         .SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)))
            {
                property.SetValueConverter(utcConverter);
            }
        }
    }
}
