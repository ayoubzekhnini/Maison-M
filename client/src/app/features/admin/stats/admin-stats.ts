import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of, switchMap } from 'rxjs';
import { AdminProductService } from '../../../core/services/admin-product-service';
import { Stats } from '../../../shared/models/catalog';

@Component({
  selector: 'app-admin-stats',
  imports: [DatePipe, DecimalPipe, RouterLink],
  templateUrl: './admin-stats.html',
})
export default class AdminStats {
  private service = inject(AdminProductService);

  protected readonly periods = [7, 30, 90];
  days = signal(30);

  stats = toSignal<Stats | null | undefined>(
    toObservable(this.days).pipe(
      switchMap(days => this.service.getStats(days).pipe(catchError(() => of(null)))),
      takeUntilDestroyed()
    )
  );

  private maxVisitors = computed(() => Math.max(1, ...(this.stats()?.daily.map(d => d.visitors) ?? [])));
  private maxViews = computed(() => Math.max(1, ...(this.stats()?.topProducts.map(p => p.views) ?? [])));

  /** Hauteur (%) d'une barre du graphique des visiteurs. */
  barHeight(visitors: number) {
    return visitors === 0 ? 0 : Math.max(4, (visitors / this.maxVisitors()) * 100);
  }

  barWidth(views: number) {
    return (views / this.maxViews()) * 100;
  }

  peak() {
    return this.maxVisitors();
  }
}
