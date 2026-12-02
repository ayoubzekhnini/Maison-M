import { CurrencyPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { Meta } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { AdminProductService } from '../../../core/services/admin-product-service';
import { Snackbar } from '../../../core/services/snackbar';
import { Product } from '../../../shared/models/product';
import { ProductFormDialog, ProductFormDialogData } from './product-form-dialog/product-form-dialog';

@Component({
  selector: 'app-admin-products',
  imports: [CurrencyPipe, MatIcon, MatButton, RouterLink],
  templateUrl: './admin-products.html',
})
export default class AdminProducts implements OnInit {
  private adminProductService = inject(AdminProductService);
  private dialog = inject(MatDialog);
  private snackbar = inject(Snackbar);
  private meta = inject(Meta);

  products = signal<Product[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  /** Id du produit en cours de suppression (désactive son bouton). */
  deletingId = signal<number | null>(null);

  ngOnInit(): void {
    this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
    this.loadProducts();
  }

  loadProducts() {
    this.loading.set(true);
    this.adminProductService.getProducts().subscribe({
      next: page => {
        this.products.set(page.data);
        this.totalCount.set(page.count);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  categoryNames(product: Product): string {
    return product.categories.map(c => c.name).join(', ');
  }

  openCreateDialog() {
    this.openDialog({});
  }

  openEditDialog(product: Product) {
    this.adminProductService.getProduct(product.id).subscribe(full => this.openDialog({ product: full }));
  }

  delete(product: Product) {
    if (!confirm(`Supprimer définitivement « ${product.name} » et ses images ?\n\nCette action est irréversible.`)) return;

    this.deletingId.set(product.id);
    this.adminProductService.deleteProduct(product.id).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.snackbar.success(`« ${product.name} » supprimé.`);
        this.loadProducts();
      },
      error: () => this.deletingId.set(null),
    });
  }

  private openDialog(data: ProductFormDialogData) {
    this.dialog
      .open(ProductFormDialog, {
        data,
        width: '46rem',
        maxWidth: '95vw',
        autoFocus: 'first-tabbable',
        panelClass: 'product-dialog', // plein écran sur téléphone (styles.scss)
      })
      .afterClosed()
      .subscribe(result => {
        // Le dialogue renvoie le produit si quelque chose a été enregistré
        if (result) this.loadProducts();
      });
  }
}
