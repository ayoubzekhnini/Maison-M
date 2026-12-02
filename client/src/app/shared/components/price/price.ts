import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { Product } from '../../models/product';

/** Prix d'un produit : en promotion, le nouveau prix est mis en avant et l'ancien barré. */
@Component({
  selector: 'app-price',
  imports: [CurrencyPipe],
  template: `
    @if (product().isOnSale) {
    <span class="flex flex-wrap items-baseline justify-center gap-x-2" [class.justify-start!]="large()">
      <span class="font-semibold text-danger" [class]="large() ? 'font-display text-4xl' : 'text-base'">
        <span class="sr-only">Prix promotionnel : </span>{{ product().currentPrice | currency }}
      </span>
      <s class="text-ink-muted" [class]="large() ? 'text-lg' : 'text-xs'">
        <span class="sr-only">Prix initial : </span>{{ product().price | currency }}
      </s>
    </span>
    } @else {
    <span class="text-ink" [class]="large() ? 'font-display text-4xl font-semibold' : 'text-base font-medium'">
      {{ product().price | currency }}
    </span>
    }
  `,
})
export class Price {
  product = input.required<Product>();
  large = input(false);
}
