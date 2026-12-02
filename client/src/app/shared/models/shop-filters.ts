import { ParamMap, Params } from '@angular/router';

/** État des filtres de la boutique. La source de vérité est l'URL : partageable, et "retour" fonctionne. */
export interface ShopFilters {
  search: string;
  category: string[];
  type: string[];
  format: string[];
  min: number | null;
  max: number | null;
  /** Masquer les produits épuisés. */
  available: boolean;
  /** Uniquement les promotions. */
  promo: boolean;
  sort: string;
  page: number;
}

export const DEFAULT_SORT = 'newest';

export const SORT_OPTIONS = [
  { value: DEFAULT_SORT, label: 'Nouveautés' },
  { value: 'priceAsc', label: 'Prix croissant' },
  { value: 'priceDesc', label: 'Prix décroissant' },
  { value: 'name', label: 'Ordre alphabétique' },
];

function toPrice(value: string | null): number | null {
  if (value === null || value.trim() === '') return null;
  const n = Number(value);
  return Number.isFinite(n) && n >= 0 ? n : null;
}

export function filtersFromParams(params: ParamMap): ShopFilters {
  const page = Number(params.get('page'));
  const sort = params.get('sort');
  return {
    search: (params.get('search') ?? '').slice(0, 100),
    category: params.getAll('category'),
    type: params.getAll('type'),
    format: params.getAll('format'),
    min: toPrice(params.get('min')),
    max: toPrice(params.get('max')),
    available: params.get('available') === '1',
    promo: params.get('promo') === '1',
    sort: SORT_OPTIONS.some(o => o.value === sort) ? sort! : DEFAULT_SORT,
    page: Number.isInteger(page) && page > 1 ? page : 1,
  };
}

/** Seules les valeurs différentes du défaut apparaissent dans l'URL. */
export function filtersToParams(f: ShopFilters): Params {
  return {
    search: f.search || null,
    category: f.category.length ? f.category : null,
    type: f.type.length ? f.type : null,
    format: f.format.length ? f.format : null,
    min: f.min,
    max: f.max,
    available: f.available ? '1' : null,
    promo: f.promo ? '1' : null,
    sort: f.sort !== DEFAULT_SORT ? f.sort : null,
    page: f.page > 1 ? f.page : null,
  };
}

export function toggleValue(list: string[], value: string): string[] {
  return list.includes(value) ? list.filter(v => v !== value) : [...list, value];
}
