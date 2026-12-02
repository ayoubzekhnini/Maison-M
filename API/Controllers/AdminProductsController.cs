using API.Dtos;
using API.Errors;
using API.Helpers;
using API.Security;
using Core.Entities;
using Core.Interfaces;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>Gestion du catalogue : réservée à l'administrateur (ajout, modification, suppression, images).</summary>
    [Route("api/admin/products")]
    [Authorize(Policy = AdminAuthOptions.PolicyName)]
    public class AdminProductsController(
        StoreContext db,
        IImageStorageService imageStorage,
        IOutputCacheStore cache,
        TimeProvider clock,
        ILogger<AdminProductsController> logger) : BaseApiController
    {
        // =====================================================================
        // Lecture (inclut les produits masqués)
        // =====================================================================

        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductToReturnDto>>> GetProducts(
            [FromQuery] string? search, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 100,
            CancellationToken ct = default)
        {
            pageIndex = Math.Max(pageIndex, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.Products.AsNoTracking().Search(search);
            var count = await query.CountAsync(ct);
            var now = clock.GetUtcNow().UtcDateTime;
            var data = await query.Sort(null, now)
                .Skip((pageIndex - 1) * pageSize).Take(pageSize)
                .Select(ProductQueries.ToListItem)
                .AsSplitQuery()
                .ToListAsync(ct);

            data.ForEach(d => d.Priced(now));
            return new PagedResult<ProductToReturnDto>(pageIndex, pageSize, count, data);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductToReturnDto>> GetProduct(int id, CancellationToken ct)
        {
            var product = await LoadDetailAsync(id, ct);
            return product is null ? NotFound(new ApiResponse(404)) : product;
        }

        // =====================================================================
        // Création / modification / suppression
        // =====================================================================

        /// <summary>Crée un produit avec ses images, en une seule requête multipart/form-data.</summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ImageFileValidator.MaxRequestSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ImageFileValidator.MaxRequestSizeBytes)]
        public async Task<ActionResult<ProductToReturnDto>> CreateProduct([FromForm] CreateProductDto dto, CancellationToken ct)
        {
            var errors = new List<string>();
            if (dto.Images.Count == 0) errors.Add("Au moins une image est obligatoire.");
            if (dto.Images.Count > ImageFileValidator.MaxImagesPerProduct)
                errors.Add($"Maximum {ImageFileValidator.MaxImagesPerProduct} images par produit.");
            if (dto.Images.Count > 0 && dto.MainImageIndex >= dto.Images.Count)
                errors.Add("L'image principale sélectionnée n'existe pas.");
            var (categories, referenceErrors) = await ValidateReferencesAsync(dto, ct);
            errors.AddRange(referenceErrors);
            if (errors.Count > 0) return ValidationError(errors);

            // Contenu réel de chaque fichier vérifié AVANT d'écrire quoi que ce soit
            var (extensions, fileErrors) = await ValidateFilesAsync(dto.Images, ct);
            if (fileErrors.Count > 0) return ValidationError(fileErrors);

            // Fichiers puis base : si la base échoue, les fichiers déjà écrits sont supprimés
            var savedUrls = new List<string>();
            try
            {
                for (var i = 0; i < dto.Images.Count; i++)
                {
                    await using var stream = dto.Images[i].OpenReadStream();
                    savedUrls.Add(await imageStorage.SaveAsync(stream, extensions[i], ct));
                }

                var product = new Product
                {
                    Name = dto.Name.Trim(),
                    Description = dto.Description.Trim(),
                    Price = dto.Price,
                    VintedUrl = dto.NormalizedVintedUrl,
                    IsActive = dto.IsActive,
                    IsSoldOut = dto.IsSoldOut,
                    ProductTypeId = dto.ProductTypeId,
                    Format = ProductFormat.Normalize(dto.Format),
                    Categories = categories,
                    DiscountPercentage = dto.DiscountPercentage,
                    DiscountStartsAt = ProductFieldsDto.ToUtc(dto.DiscountStartsAt),
                    DiscountEndsAt = ProductFieldsDto.ToUtc(dto.DiscountEndsAt)
                };
                for (var i = 0; i < savedUrls.Count; i++)
                    product.AddImage(savedUrls[i], isMain: i == dto.MainImageIndex);

                db.Products.Add(product);
                await db.SaveChangesAsync(ct);
                await EvictCacheAsync();

                logger.LogInformation("Produit {ProductId} créé ({Count} image(s))", product.Id, savedUrls.Count);
                return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, await LoadDetailAsync(product.Id, ct));
            }
            catch
            {
                foreach (var url in savedUrls) await imageStorage.DeleteAsync(url, CancellationToken.None);
                throw;
            }
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ProductToReturnDto>> UpdateProduct(int id, UpdateProductDto dto, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Categories).FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFound(new ApiResponse(404));

            var (categories, errors) = await ValidateReferencesAsync(dto, ct);
            if (errors.Count > 0) return ValidationError(errors);

            product.Name = dto.Name.Trim();
            product.Description = dto.Description.Trim();
            product.Price = dto.Price;
            product.VintedUrl = dto.NormalizedVintedUrl;
            product.IsActive = dto.IsActive;
            product.IsSoldOut = dto.IsSoldOut;
            product.ProductTypeId = dto.ProductTypeId;
            product.Format = ProductFormat.Normalize(dto.Format);
            product.DiscountPercentage = dto.DiscountPercentage;
            product.DiscountStartsAt = ProductFieldsDto.ToUtc(dto.DiscountStartsAt);
            product.DiscountEndsAt = ProductFieldsDto.ToUtc(dto.DiscountEndsAt);

            // On ne touche qu'aux liaisons qui changent
            foreach (var removed in product.Categories.Where(c => categories.All(n => n.Id != c.Id)).ToList())
                product.Categories.Remove(removed);
            foreach (var added in categories.Where(n => product.Categories.All(c => c.Id != n.Id)))
                product.Categories.Add(added);
            product.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            await EvictCacheAsync();
            logger.LogInformation("Produit {ProductId} modifié", id);

            return await LoadDetailAsync(id, ct) ?? throw new InvalidOperationException("Produit introuvable après modification.");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFound(new ApiResponse(404));

            var urls = product.Images.Select(i => i.Url).ToList();
            db.Products.Remove(product); // les lignes d'images partent en cascade
            await db.SaveChangesAsync(ct);
            await EvictCacheAsync();

            // Les fichiers ne sont supprimés qu'une fois la base à jour
            foreach (var url in urls) await imageStorage.DeleteAsync(url, CancellationToken.None);

            logger.LogInformation("Produit {ProductId} supprimé", id);
            return NoContent();
        }

        // =====================================================================
        // Images
        // =====================================================================

        [HttpPost("{id:int}/images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ImageFileValidator.MaxRequestSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ImageFileValidator.MaxRequestSizeBytes)]
        public async Task<ActionResult<ProductToReturnDto>> AddImages(int id, [FromForm] List<IFormFile> images, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFound(new ApiResponse(404));

            if (images.Count == 0) return ValidationError(["Aucune image envoyée."]);
            if (product.Images.Count + images.Count > ImageFileValidator.MaxImagesPerProduct)
                return ValidationError([$"Maximum {ImageFileValidator.MaxImagesPerProduct} images par produit ({product.Images.Count} déjà présentes)."]);

            var (extensions, fileErrors) = await ValidateFilesAsync(images, ct);
            if (fileErrors.Count > 0) return ValidationError(fileErrors);

            var savedUrls = new List<string>();
            try
            {
                for (var i = 0; i < images.Count; i++)
                {
                    await using var stream = images[i].OpenReadStream();
                    var url = await imageStorage.SaveAsync(stream, extensions[i], ct);
                    savedUrls.Add(url);
                    product.AddImage(url);
                }

                product.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                await EvictCacheAsync();
            }
            catch
            {
                foreach (var url in savedUrls) await imageStorage.DeleteAsync(url, CancellationToken.None);
                throw;
            }

            return (await LoadDetailAsync(id, ct))!;
        }

        [HttpPut("{id:int}/images/{imageId:int}/main")]
        public async Task<ActionResult<ProductToReturnDto>> SetMainImage(int id, int imageId, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);
            var image = product?.Images.FirstOrDefault(i => i.Id == imageId);
            if (product is null || image is null) return NotFound(new ApiResponse(404));

            if (!image.IsMain)
            {
                // Deux enregistrements : sinon l'index unique "une seule image principale"
                // pourrait être violé un court instant (deux lignes IsMain = 1).
                foreach (var img in product.Images) img.IsMain = false;
                await db.SaveChangesAsync(ct);

                product.SetMainImage(imageId);
                product.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                await EvictCacheAsync();
            }

            return (await LoadDetailAsync(id, ct))!;
        }

        [HttpPut("{id:int}/images/order")]
        public async Task<ActionResult<ProductToReturnDto>> ReorderImages(int id, ReorderImagesDto dto, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFound(new ApiResponse(404));

            if (!product.ReorderImages(dto.ImageIds))
                return ValidationError(["La liste doit contenir chaque image du produit exactement une fois."]);

            product.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            await EvictCacheAsync();
            return (await LoadDetailAsync(id, ct))!;
        }

        [HttpDelete("{id:int}/images/{imageId:int}")]
        public async Task<ActionResult<ProductToReturnDto>> DeleteImage(int id, int imageId, CancellationToken ct)
        {
            var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id, ct);
            var image = product?.Images.FirstOrDefault(i => i.Id == imageId);
            if (product is null || image is null) return NotFound(new ApiResponse(404));

            if (product.Images.Count == 1)
                return ValidationError(["Un produit doit garder au moins une image."]);

            // Suppression enregistrée AVANT la promotion d'une autre image principale (index unique)
            var wasMain = image.IsMain;
            db.ProductImages.Remove(image);
            await db.SaveChangesAsync(ct);

            if (wasMain)
            {
                product.Images.Where(i => i.Id != imageId).OrderBy(i => i.DisplayOrder).First().IsMain = true;
            }
            product.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            await EvictCacheAsync();

            await imageStorage.DeleteAsync(image.Url, CancellationToken.None);
            return (await LoadDetailAsync(id, ct))!;
        }

        // =====================================================================
        // Utilitaires
        // =====================================================================

        private async Task<ProductToReturnDto?> LoadDetailAsync(int id, CancellationToken ct)
        {
            var product = await db.Products.AsNoTracking().Where(p => p.Id == id).Select(ProductQueries.ToDetail)
                .AsSplitQuery().FirstOrDefaultAsync(ct);
            return product?.Priced(clock.GetUtcNow().UtcDateTime);
        }

        private ValueTask EvictCacheAsync() => cache.EvictByTagAsync(CachePolicies.Catalog, CancellationToken.None);

        /// <summary>Vérifie le type et les catégories demandés ; renvoie les catégories chargées.</summary>
        private async Task<(List<ProductCategory> Categories, List<string> Errors)> ValidateReferencesAsync(
            ProductFieldsDto dto, CancellationToken ct)
        {
            var errors = new List<string>();
            if (!await db.ProductTypes.AnyAsync(t => t.Id == dto.ProductTypeId, ct))
                errors.Add("Le type de produit n'existe pas.");

            var ids = dto.CategoryIds.Distinct().ToList();
            var categories = await db.ProductCategories.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
            if (categories.Count != ids.Count)
                errors.Add("Une des catégories n'existe pas.");

            return (categories, errors);
        }

        private static async Task<(List<string> Extensions, List<string> Errors)> ValidateFilesAsync(
            IReadOnlyList<IFormFile> files, CancellationToken ct)
        {
            var extensions = new List<string>();
            var errors = new List<string>();
            foreach (var file in files)
            {
                var (extension, error) = await ImageFileValidator.ValidateAsync(file, ct);
                if (error != null) errors.Add(error);
                else extensions.Add(extension!);
            }
            return (extensions, errors);
        }

        private BadRequestObjectResult ValidationError(IEnumerable<string> errors)
            => BadRequest(new ApiValidationErrorResponse { Errors = errors });
    }
}
