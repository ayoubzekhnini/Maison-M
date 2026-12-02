import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_URL } from '../config/shop.config';
import { Facets, Stats } from '../../shared/models/catalog';
import { Pagination } from '../../shared/models/pagination';
import { Product, RefItem } from '../../shared/models/product';

/** Champs communs à la création et à la modification. */
export interface ProductFields {
  name: string;
  description: string;
  price: number;
  productTypeId: number;
  /** Au moins une catégorie. */
  categoryIds: number[];
  /** Contenance / format, ou chaîne vide. */
  format: string;
  isActive: boolean;
  isSoldOut: boolean;
  /** Lien de l'annonce Vinted, ou chaîne vide. */
  vintedUrl: string;
  /** null = pas de promotion */
  discountPercentage: number | null;
  /** Dates ISO en UTC ou null */
  discountStartsAt: string | null;
  discountEndsAt: string | null;
}

export interface CreateProductRequest extends ProductFields {
  images: File[];
  mainImageIndex: number;
}

/**
 * Appels d'administration du catalogue.
 * Ce service ne « protège » rien : l'API vérifie la session admin (cookie) sur chaque endpoint.
 */
@Injectable({ providedIn: 'root' })
export class AdminProductService {
  private http = inject(HttpClient);
  private baseUrl = API_URL + 'admin/products';

  getProducts(pageSize = 100) {
    const params = new HttpParams().set('pageSize', pageSize).set('pageIndex', 1);
    return this.http.get<Pagination<Product>>(this.baseUrl, { params });
  }

  getProduct(id: number) {
    return this.http.get<Product>(`${this.baseUrl}/${id}`);
  }

  // Les listes de catégories / types sont publiques
  getCategories() {
    return this.http.get<RefItem[]>(`${API_URL}products/categories`);
  }

  getTypes() {
    return this.http.get<RefItem[]>(`${API_URL}products/types`);
  }

  /** Formats déjà utilisés, proposés à la saisie pour rester homogène. */
  getFilters() {
    return this.http.get<Facets>(`${API_URL}products/filters`);
  }

  getStats(days: number) {
    return this.http.get<Stats>(`${API_URL}admin/stats`, { params: new HttpParams().set('days', days) });
  }

  /**
   * Envoie le produit ET ses images en une seule requête multipart/form-data.
   * Le Content-Type n'est pas fixé : le navigateur ajoute lui-même le "boundary" des champs.
   */
  createProduct(request: CreateProductRequest) {
    const form = new FormData();
    form.append('name', request.name);
    form.append('description', request.description);
    form.append('price', String(request.price));
    form.append('productTypeId', String(request.productTypeId));
    request.categoryIds.forEach(id => form.append('categoryIds', String(id)));
    if (request.format.trim()) form.append('format', request.format.trim());
    form.append('isActive', String(request.isActive));
    form.append('isSoldOut', String(request.isSoldOut));
    form.append('mainImageIndex', String(request.mainImageIndex));
    if (request.vintedUrl.trim()) form.append('vintedUrl', request.vintedUrl.trim());
    if (request.discountPercentage != null) form.append('discountPercentage', String(request.discountPercentage));
    if (request.discountStartsAt) form.append('discountStartsAt', request.discountStartsAt);
    if (request.discountEndsAt) form.append('discountEndsAt', request.discountEndsAt);
    request.images.forEach(file => form.append('images', file, file.name));

    return this.http.post<Product>(this.baseUrl, form);
  }

  updateProduct(id: number, request: ProductFields) {
    return this.http.put<Product>(`${this.baseUrl}/${id}`, request);
  }

  deleteProduct(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  reorderImages(productId: number, imageIds: number[]) {
    return this.http.put<Product>(`${this.baseUrl}/${productId}/images/order`, { imageIds });
  }

  addImages(productId: number, images: File[]) {
    const form = new FormData();
    images.forEach(file => form.append('images', file, file.name));
    return this.http.post<Product>(`${this.baseUrl}/${productId}/images`, form);
  }

  setMainImage(productId: number, imageId: number) {
    return this.http.put<Product>(`${this.baseUrl}/${productId}/images/${imageId}/main`, {});
  }

  deleteImage(productId: number, imageId: number) {
    return this.http.delete<Product>(`${this.baseUrl}/${productId}/images/${imageId}`);
  }
}
