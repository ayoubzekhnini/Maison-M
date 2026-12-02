using System.Reflection;
using System.Text.Json;
using Core.Entities;
using Infrastructure.Data.SeedData;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data
{
    public static class StoreContextSeed
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Remplit une base VIERGE (catégories, types, produits d'exemple).
        /// Ne fait rien dès que des catégories existent : supprimer des produits depuis
        /// l'administration ne les fait donc jamais réapparaître au redémarrage.
        /// </summary>
        public static async Task SeedAsync(StoreContext context, ILogger logger)
        {
            if (await context.ProductCategories.AnyAsync()) return;

            context.ProductCategories.AddRange(ReadSeedFile<List<ProductCategory>>("categories.json"));
            context.ProductTypes.AddRange(ReadSeedFile<List<ProductType>>("types.json"));
            await context.SaveChangesAsync();

            var types = await context.ProductTypes.ToDictionaryAsync(t => t.Name, t => t.Id, StringComparer.OrdinalIgnoreCase);
            var categories = await context.ProductCategories.ToDictionaryAsync(c => c.Name, StringComparer.OrdinalIgnoreCase);

            foreach (var item in ReadSeedFile<List<ProductSeedDto>>("products.json"))
            {
                if (!types.TryGetValue(item.ProductTypeName, out var typeId))
                    throw new InvalidOperationException($"Produit '{item.Name}' : type inconnu '{item.ProductTypeName}'.");
                var productCategories = item.ProductCategoryNames
                    .Select(name => categories.TryGetValue(name, out var category)
                        ? category
                        : throw new InvalidOperationException($"Produit '{item.Name}' : catégorie inconnue '{name}'."))
                    .ToList();

                var product = new Product
                {
                    Name = item.Name,
                    Description = item.Description,
                    Price = item.Price,
                    ProductTypeId = typeId,
                    Format = item.Format,
                    Categories = productCategories
                };
                if (!string.IsNullOrWhiteSpace(item.PictureUrl)) product.AddImage(item.PictureUrl);
                context.Products.Add(product);
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Base vierge : catégories, types et produits d'exemple créés.");
        }

        /// <summary>Lit un fichier de seed embarqué dans l'assembly (aucun fichier à déployer).</summary>
        private static T ReadSeedFile<T>(string fileName)
        {
            var resourceName = $"Infrastructure.SeedData.{fileName}";
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"Ressource de seed introuvable : {resourceName}");

            return JsonSerializer.Deserialize<T>(stream, JsonOptions)
                ?? throw new InvalidOperationException($"Fichier de seed vide ou invalide : {fileName}");
        }
    }
}
