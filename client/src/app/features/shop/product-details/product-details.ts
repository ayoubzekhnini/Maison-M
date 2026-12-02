import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { VINTED_PROFILE_URL } from '../../../core/config/shop.config';
import { ShopService } from '../../../core/services/shop-service';
import { Price } from '../../../shared/components/price/price';
import { Product } from '../../../shared/models/product';

@Component({
  selector: 'app-product-details',
  imports: [DatePipe, DecimalPipe, Price, RouterLink, MatIcon],
  templateUrl: './product-details.html',
  styleUrl: './product-details.scss',
})
export default class ProductDetails implements OnInit {
  private activatedRoute = inject(ActivatedRoute);
  private shopService = inject(ShopService);
  private title = inject(Title);
  private meta = inject(Meta);

  product = signal<Product | null>(null);
  /** Image affichée en grand (l'image principale au chargement). */
  selectedImageUrl = signal<string | null>(null);

  /** Annonce Vinted du produit si elle est renseignée, sinon la boutique Vinted. */
  vintedUrl = computed(() => this.product()?.vintedUrl || VINTED_PROFILE_URL);
  hasOwnListing = computed(() => !!this.product()?.vintedUrl);
  protected readonly profileUrl = VINTED_PROFILE_URL;

  ngOnInit(): void {
    // ParamMap observable : la page se met à jour si on passe d'un produit à un autre sans quitter la route
    this.activatedRoute.paramMap.subscribe(params => {
      const id = Number(params.get('id'));
      if (Number.isInteger(id) && id > 0) this.load(id);
    });
  }

  private load(id: number) {
    this.shopService.getProduct(id).subscribe(product => {
      this.product.set(product);
      this.selectedImageUrl.set(product.pictureUrl);
      this.title.setTitle(`${product.name} — Maison M`);
      this.meta.updateTag({ name: 'description', content: product.description.slice(0, 155) });
    });
  }
}
