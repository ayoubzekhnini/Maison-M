export interface FacetOption {
  value: string;
  label: string;
  count: number;
}

/** Valeurs proposées par les filtres de la boutique. */
export interface Facets {
  categories: FacetOption[];
  types: FacetOption[];
  formats: FacetOption[];
  minPrice: number;
  maxPrice: number;
  /** Nombre de produits en promotion en ce moment. */
  promoCount: number;
}

export interface UniverseProduct {
  id: number;
  name: string;
  pictureUrl: string | null;
  /** Renseigné seulement si une promotion est en cours. */
  discountPercentage: number | null;
}

export interface Universe {
  slug: string;
  name: string;
  count: number;
  products: UniverseProduct[];
}

export interface Universes {
  categories: Universe[];
  bundles: Universe | null;
}

export interface DayStat {
  date: string;
  visitors: number;
  pageViews: number;
}

export interface Stats {
  today: DayStat;
  periodDays: number;
  visitors: number;
  pageViews: number;
  productViews: number;
  daily: DayStat[];
  topProducts: { id: number; name: string; pictureUrl: string | null; views: number }[];
}

/** Identifiant d'URL du type "Coffret". */
export const BUNDLE_SLUG = 'coffret';
