export interface ProductImage {
  id: number;
  url: string;
  isMain: boolean;
  displayOrder: number;
}

/** Catégorie ou type : identifiant, nom affiché et identifiant d'URL. */
export interface RefItem {
  id: number;
  name: string;
  slug: string;
}

export interface Product {
  id: number;
  name: string;
  /** Vide dans les listes : seule la fiche produit renvoie la description complète. */
  description: string;
  /** Prix de base (barré quand une promotion est en cours). */
  price: number;
  /** Prix affiché maintenant (calculé par l'API). */
  currentPrice: number;
  isOnSale: boolean;
  /** Côté public : renseignés uniquement pendant la promotion. */
  discountPercentage: number | null;
  discountStartsAt: string | null;
  discountEndsAt: string | null;
  /** Contenance / format, ex : "60 ml" (facultatif). */
  format: string | null;
  /** Lien de l'annonce Vinted du produit (sinon : lien vers le profil Vinted). */
  vintedUrl: string | null;
  isSoldOut: boolean;
  /** Faux = masqué de la boutique (visible uniquement dans l'administration). */
  isActive: boolean;
  createdAt: string;
  /** URL de l'image principale (raccourci pour les listes). */
  pictureUrl: string | null;
  /** Toutes les images, dans l'ordre de la galerie (fiche produit uniquement). */
  images: ProductImage[];
  productType: string;
  productTypeSlug: string;
  productTypeId: number;
  categories: RefItem[];
}
