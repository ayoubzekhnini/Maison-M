using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Config
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
            builder.Property(p => p.Description).IsRequired().HasMaxLength(5000);
            builder.Property(p => p.Price).HasColumnType("decimal(18,2)");
            builder.Property(p => p.VintedUrl).HasMaxLength(500);
            builder.Property(p => p.IsActive).HasDefaultValue(true);
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("now()");

            // Règle métier garantie par la base, même si un bug passe la validation de l'API
            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "\"Price\" >= 0");
                t.HasCheckConstraint("CK_Products_DiscountPercentage",
                    "\"DiscountPercentage\" IS NULL OR (\"DiscountPercentage\" >= 1 AND \"DiscountPercentage\" <= 90)");
                t.HasCheckConstraint("CK_Products_DiscountPeriod",
                    "\"DiscountStartsAt\" IS NULL OR \"DiscountEndsAt\" IS NULL OR \"DiscountEndsAt\" > \"DiscountStartsAt\"");
            });
            builder.Property(p => p.DiscountPercentage).HasColumnType("decimal(5,2)");

            builder.Property(p => p.Format).HasMaxLength(30);

            // Restrict : impossible de supprimer un type encore utilisé
            builder.HasOne(p => p.ProductType).WithMany()
                .HasForeignKey(p => p.ProductTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Plusieurs catégories par produit (table de liaison)
            builder.HasMany(p => p.Categories).WithMany(c => c.Products)
                .UsingEntity<Dictionary<string, object>>(
                    "ProductCategoryLinks",
                    right => right.HasOne<ProductCategory>().WithMany().HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<Product>().WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade),
                    join =>
                    {
                        join.HasKey("ProductId", "CategoryId");
                        join.HasIndex("CategoryId");
                    });

            // Cascade : supprimer un produit supprime ses lignes d'images
            builder.HasMany(p => p.Images).WithOne(i => i.Product)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // La boutique filtre sur IsActive et trie par date / nom
            builder.HasIndex(p => new { p.IsActive, p.CreatedAt });
            builder.HasIndex(p => p.Name);
        }
    }

    public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(EntityTypeBuilder<ProductImage> builder)
        {
            builder.Property(i => i.Url).IsRequired().HasMaxLength(500);
            builder.Property(i => i.CreatedAt).HasDefaultValueSql("now()");

            // Galerie lue dans l'ordre d'affichage
            builder.HasIndex(i => new { i.ProductId, i.DisplayOrder });

            // Une seule image principale par produit (index unique partiel PostgreSQL)
            builder.HasIndex(i => i.ProductId)
                .IsUnique()
                .HasFilter("\"IsMain\"")
                .HasDatabaseName("IX_ProductImages_ProductId_Main");
        }
    }

    public class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
    {
        public void Configure(EntityTypeBuilder<ProductCategory> builder)
        {
            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Slug).IsRequired().HasMaxLength(60);
            builder.HasIndex(c => c.Name).IsUnique();
            builder.HasIndex(c => c.Slug).IsUnique();
        }
    }

    public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
    {
        public void Configure(EntityTypeBuilder<ProductType> builder)
        {
            builder.Property(t => t.Name).IsRequired().HasMaxLength(100);
            builder.Property(t => t.Slug).IsRequired().HasMaxLength(60);
            builder.HasIndex(t => t.Name).IsUnique();
            builder.HasIndex(t => t.Slug).IsUnique();
        }
    }
}
