import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Facets, Universes } from '../../shared/models/catalog';
import { Pagination } from '../../shared/models/pagination';
import { Product } from '../../shared/models/product';
import { ShopFilters } from '../../shared/models/shop-filters';
import { API_URL } from '../config/shop.config';
import { SKIP_LOADING } from '../contexts/skip-loading';

export const PAGE_SIZE = 12;

/** Lecture publique du catalogue (aucune authentification). */
@Injectable({ providedIn: 'root' })
export class ShopService {
  private http = inject(HttpClient);
  private baseUrl = API_URL + 'products';

  getProducts(filters: ShopFilters) {
    let params = new HttpParams().set('pageSize', PAGE_SIZE).set('pageIndex', filters.page).set('sort', filters.sort);

    for (const value of filters.category) params = params.append('category', value);
    for (const value of filters.type) params = params.append('type', value);
    for (const value of filters.format) params = params.append('format', value);
    if (filters.search) params = params.set('search', filters.search);
    if (filters.min !== null) params = params.set('minPrice', filters.min);
    if (filters.max !== null) params = params.set('maxPrice', filters.max);
    if (filters.available) params = params.set('available', true);
    if (filters.promo) params = params.set('promo', true);

    // La boutique affiche son propre indicateur : pas de voile plein écran à chaque filtre
    return this.http.get<Pagination<Product>>(this.baseUrl, { params, context: quiet() });
  }

  getProduct(id: number) {
    return this.http.get<Product>(`${this.baseUrl}/${id}`);
  }

  getFilters() {
    return this.http.get<Facets>(`${this.baseUrl}/filters`, { context: quiet() });
  }

  getUniverses() {
    return this.http.get<Universes>(`${this.baseUrl}/universes`, { context: quiet() });
  }
}

function quiet() {
  return new HttpContext().set(SKIP_LOADING, true);
}
