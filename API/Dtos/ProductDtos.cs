using System.ComponentModel.DataAnnotations;
using API.Helpers;
using Core.Entities;

namespace API.Dtos
{
    // =====================================================================
    // Sortie
    // =====================================================================

    public class ProductToReturnDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        /// <summary>Prix de base (barré quand une promotion est en cours).</summary>
        public decimal Price { get; set; }

        /// <summary>Prix affiché maintenant (= Price sans promotion).</summary>
        public decimal CurrentPrice { get; set; }
        public bool IsOnSale { get; set; }
        public decimal? DiscountPercentage { get; set; }
        public DateTime? DiscountStartsAt { get; set; }
        public DateTime? DiscountEndsAt { get; set; }

        public string? Format { get; set; }
        public string? VintedUrl { get; set; }
        public bool IsSoldOut { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>URL (relative au site) de l'image principale.</summary>
        public string? PictureUrl { get; set; }

        /// <summary>Toutes les images, dans l'ordre de la galerie (renseigné pour une fiche produit).</summary>
        public List<ProductImageDto> Images { get; set; } = [];

        public string ProductType { get; set; } = string.Empty;
        public string ProductTypeSlug { get; set; } = string.Empty;
        public int ProductTypeId { get; set; }
        public List<RefDto> Categories { get; set; } = [];

        /// <summary>Calcule le prix du moment. Utilisé tel quel par l'administration.</summary>
        public ProductToReturnDto Priced(DateTime nowUtc)
        {
            IsOnSale = Pricing.IsDiscountActive(DiscountPercentage, DiscountStartsAt, DiscountEndsAt, nowUtc);
            CurrentPrice = IsOnSale ? Pricing.Discounted(Price, DiscountPercentage!.Value) : Price;
            return this;
        }

        /// <summary>Version publique : une promotion programmée ou terminée n'est pas divulguée.</summary>
        public ProductToReturnDto ForVisitors(DateTime nowUtc)
        {
            Priced(nowUtc);
            if (!IsOnSale) { DiscountPercentage = null; DiscountStartsAt = null; DiscountEndsAt = null; }
            return this;
        }
    }

    /// <summary>Catégorie ou type : identifiant, nom affiché et identifiant d'URL.</summary>
    public class RefDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
    }

    public class ProductImageDto
    {
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;
        public bool IsMain { get; set; }
        public int DisplayOrder { get; set; }
    }

    public record PagedResult<T>(int PageIndex, int PageSize, int Count, IReadOnlyList<T> Data);

    // =====================================================================
    // Entrée (admin)
    // =====================================================================

    /// <summary>
    /// Champs communs à la création et à la modification d'un produit.
    /// Règles écrites UNE fois ici, vérifiées automatiquement par [ApiController] (réponse 400 sinon).
    /// </summary>
    public abstract class ProductFieldsDto : IValidatableObject
    {
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit faire entre 2 et 100 caractères.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "La description est obligatoire.")]
        [StringLength(5000, MinimumLength = 10, ErrorMessage = "La description doit faire entre 10 et 5000 caractères.")]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "Le prix doit être compris entre 0,01 et 100 000.")]
        public decimal Price { get; set; }

        /// <summary>Lien de l'annonce Vinted (facultatif). Uniquement https://…vinted.fr/…</summary>
        [StringLength(500, ErrorMessage = "Le lien Vinted est trop long.")]
        public string? VintedUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Le type de produit est obligatoire.")]
        public int ProductTypeId { get; set; }

        [MinLength(1, ErrorMessage = "Choisissez au moins une catégorie.")]
        [MaxLength(20, ErrorMessage = "Trop de catégories.")]
        public List<int> CategoryIds { get; set; } = [];

        /// <summary>Contenance / format (facultatif), ex : "60 ml".</summary>
        [StringLength(30, ErrorMessage = "Le format est limité à 30 caractères.")]
        public string? Format { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsSoldOut { get; set; }

        /// <summary>Promotion en % (1 à 90). Vide = pas de promotion.</summary>
        [Range(typeof(decimal), "1", "90", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
            ErrorMessage = "La réduction doit être comprise entre 1 % et 90 %.")]
        public decimal? DiscountPercentage { get; set; }

        /// <summary>Dates de la promotion (facultatives), envoyées en UTC.</summary>
        public DateTime? DiscountStartsAt { get; set; }
        public DateTime? DiscountEndsAt { get; set; }

        public static DateTime? ToUtc(DateTime? value) => value?.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null
        };

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DiscountStartsAt.HasValue && DiscountEndsAt.HasValue && ToUtc(DiscountEndsAt) <= ToUtc(DiscountStartsAt))
                yield return new ValidationResult("La fin de la promotion doit être après son début.", [nameof(DiscountEndsAt)]);

            if (DiscountPercentage is null && (DiscountStartsAt.HasValue || DiscountEndsAt.HasValue))
                yield return new ValidationResult("Des dates de promotion sont indiquées sans pourcentage.", [nameof(DiscountPercentage)]);

            if (!string.IsNullOrWhiteSpace(VintedUrl) && !VintedLink.IsValid(VintedUrl))
                yield return new ValidationResult(
                    "Le lien Vinted doit commencer par https:// et pointer vers vinted.fr.", [nameof(VintedUrl)]);
        }

        /// <summary>Lien nettoyé : null si vide.</summary>
        public string? NormalizedVintedUrl => string.IsNullOrWhiteSpace(VintedUrl) ? null : VintedUrl.Trim();
    }

    /// <summary>Création : champs communs + images, en multipart/form-data.</summary>
    public class CreateProductDto : ProductFieldsDto
    {
        public List<IFormFile> Images { get; set; } = [];

        [Range(0, ImageFileValidator.MaxImagesPerProduct - 1, ErrorMessage = "Index de l'image principale invalide.")]
        public int MainImageIndex { get; set; }
    }

    /// <summary>Modification des informations (JSON). Les images ont leurs propres endpoints.</summary>
    public class UpdateProductDto : ProductFieldsDto;

    public class ReorderImagesDto
    {
        /// <summary>Identifiants de TOUTES les images du produit, dans le nouvel ordre.</summary>
        [Required, MinLength(1)]
        public List<int> ImageIds { get; set; } = [];
    }

    public class LoginDto
    {
        [Required, StringLength(254)]
        public string Email { get; set; } = string.Empty;

        // Longueur bornée : évite qu'un très long mot de passe ne force un calcul de hash coûteux
        [Required, StringLength(200)]
        public string Password { get; set; } = string.Empty;
    }
}
