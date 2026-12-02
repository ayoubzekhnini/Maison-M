using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Config
{
    public class DailyStatConfiguration : IEntityTypeConfiguration<DailyStat>
    {
        public void Configure(EntityTypeBuilder<DailyStat> builder) => builder.HasKey(s => s.Date);
    }

    public class ProductDailyViewConfiguration : IEntityTypeConfiguration<ProductDailyView>
    {
        public void Configure(EntityTypeBuilder<ProductDailyView> builder)
        {
            builder.HasKey(v => new { v.ProductId, v.Date });
            builder.HasIndex(v => v.Date);
            builder.HasOne(v => v.Product).WithMany().HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class VisitorHashConfiguration : IEntityTypeConfiguration<VisitorHash>
    {
        public void Configure(EntityTypeBuilder<VisitorHash> builder)
        {
            builder.HasKey(v => new { v.Date, v.Hash });
            builder.Property(v => v.Hash).HasMaxLength(64).IsUnicode(false);
        }
    }

    public class DailySaltConfiguration : IEntityTypeConfiguration<DailySalt>
    {
        public void Configure(EntityTypeBuilder<DailySalt> builder)
        {
            builder.HasKey(s => s.Date);
            builder.Property(s => s.Salt).HasMaxLength(32);
        }
    }
}
