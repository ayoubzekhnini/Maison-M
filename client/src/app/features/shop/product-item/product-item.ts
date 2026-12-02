import { DecimalPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NEW_PRODUCT_DAYS } from '../../../core/config/shop.config';
import { Price } from '../../../shared/components/price/price';
import { Product } from '../../../shared/models/product';

@Component({
  selector: 'app-product-item',
  imports: [RouterLink, DecimalPipe, Price],
  templateUrl: './product-item.html',
  styleUrl: './product-item.scss',
})
export class ProductItem {
  product = input.required<Product>();

  /** Le badge « Nouveau » n'apparaît que pour les produits récemment ajoutés. */
  isNew = computed(() => {
    const ageMs = Date.now() - new Date(this.product().createdAt).getTime();
    return ageMs < NEW_PRODUCT_DAYS * 24 * 60 * 60 * 1000;
  });
}
