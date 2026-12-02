import { CdkTrapFocus } from '@angular/cdk/a11y';
import { CurrencyPipe, DOCUMENT } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatIcon } from '@angular/material/icon';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, map, of, Subject, switchMap, tap } from 'rxjs';
import { PAGE_SIZE, ShopService } from '../../core/services/shop-service';
import { BUNDLE_SLUG, Facets } from '../../shared/models/catalog';
import { Pagination } from '../../shared/models/pagination';
import { AppSelect } from '../../shared/components/app-select/app-select';
import { Product } from '../../shared/models/product';
import {
  filtersFromParams,
  filtersToParams,
  ShopFilters,
  SORT_OPTIONS,
  toggleValue,
} from '../../shared/models/shop-filters';
import { FilterPanel } from './filter-panel/filter-panel';
import { ProductItem } from './product-item/product-item';

/** Un filtre actif, affiché en pastille supprimable. */
interface ActiveFilter {
  key: string;
  label: string;
  remove: Partial<ShopFilters>;
}

@Component({
  selector: 'app-shop',
  imports: [MatIcon, ProductItem, FilterPanel, CdkTrapFocus, AppSelect],
  templateUrl: './shop.html',
  styleUrl: './shop.scss',
  providers: [CurrencyPipe],
  host: { '(document:keydown.escape)': 'drawerOpen.set(false)' },
})
export default class ShopComponent implements OnInit {
  private shopService = inject(ShopService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private title = inject(Title);
  private currency = inject(CurrencyPipe);
  private document = inject(DOCUMENT);
  private destroyRef = inject(DestroyRef);

  protected readonly sortOptions = SORT_OPTIONS;

  /** Les filtres viennent de l'URL. */
  filters = toSignal(this.route.queryParamMap.pipe(map(filtersFromParams)), {
    initialValue: filtersFromParams(this.route.snapshot.queryParamMap),
  });

  facets = signal<Facets>({ categories: [], types: [], formats: [], minPrice: 0, maxPrice: 0, promoCount: 0 });
  products = signal<Pagination<Product> | null>(null);
  isLoading = signal(true);
  failed = signal(false);
  drawerOpen = signal(false);

  private searchTyped = new Subject<string>();

  count = computed(() => this.products()?.count ?? 0);
  totalPages = computed(() => Math.max(1, Math.ceil(this.count() / PAGE_SIZE)));

  /** Le raccourci "Coffrets" n'apparaît que s'il existe au moins un coffret. */
  hasBundles = computed(() => this.facets().types.some(t => t.value === BUNDLE_SLUG));
  bundlesSelected = computed(() => this.filters().type.includes(BUNDLE_SLUG));

  activeFilters = computed<ActiveFilter[]>(() => {
    const f = this.filters();
    const facets = this.facets();
    const label = (options: Facets['types'], value: string) => options.find(o => o.value === value)?.label ?? value;
    const list: ActiveFilter[] = [];

    if (f.search) list.push({ key: 'search', label: `« ${f.search} »`, remove: { search: '' } });
    for (const v of f.category) {
      list.push({ key: 'c-' + v, label: label(facets.categories, v), remove: { category: toggleValue(f.category, v) } });
    }
    for (const v of f.type) {
      list.push({ key: 't-' + v, label: label(facets.types, v), remove: { type: toggleValue(f.type, v) } });
    }
    for (const v of f.format) list.push({ key: 'f-' + v, label: v, remove: { format: toggleValue(f.format, v) } });
    if (f.min !== null || f.max !== null) {
      const money = (n: number) => this.currency.transform(n) ?? `${n} €`;
      const text =
        f.min !== null && f.max !== null ? `${money(f.min)} – ${money(f.max)}`
        : f.min !== null ? `Dès ${money(f.min)}`
        : `Jusqu’à ${money(f.max!)}`;
      list.push({ key: 'price', label: text, remove: { min: null, max: null } });
    }
    if (f.available) list.push({ key: 'available', label: 'Disponibles', remove: { available: false } });
    if (f.promo) list.push({ key: 'promo', label: 'En promotion', remove: { promo: false } });

    return list;
  });

  /** Nombre affiché sur le bouton « Filtres » (les catégories ont leurs propres boutons). */
  panelFilterCount = computed(() => {
    const f = this.filters();
    return f.type.length + f.format.length + (f.min !== null || f.max !== null ? 1 : 0) + (f.available ? 1 : 0) + (f.promo ? 1 : 0);
  });

  constructor() {
    // Tiroir ouvert : la page derrière ne défile plus
    effect(() => (this.document.body.style.overflow = this.drawerOpen() ? 'hidden' : ''));
    this.destroyRef.onDestroy(() => (this.document.body.style.overflow = ''));

    // Recherche pendant la frappe, sans lancer une requête à chaque lettre
    this.searchTyped
      .pipe(debounceTime(350), map(v => v.trim()), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(search => {
        if (search !== this.filters().search) this.update({ search }, true);
      });

    // Chaque changement d'URL recharge la liste ; switchMap annule la requête précédente
    this.route.queryParamMap
      .pipe(
        map(filtersFromParams),
        tap(() => {
          this.isLoading.set(true);
          this.failed.set(false);
        }),
        switchMap(filters =>
          this.shopService.getProducts(filters).pipe(
            catchError(() => {
              this.failed.set(true);
              return of(null);
            })
          )
        ),
        takeUntilDestroyed()
      )
      .subscribe(page => {
        this.products.set(page);
        this.isLoading.set(false);
      });
  }

  ngOnInit(): void {
    this.title.setTitle('Boutique — Maison M');
    this.shopService.getFilters().subscribe(facets => this.facets.set(facets));
  }

  /** Modifie des filtres (retour en page 1) en gardant la position de défilement. */
  update(patch: Partial<ShopFilters>, replaceUrl = false) {
    const next: ShopFilters = { ...this.filters(), page: 1, ...patch };
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: filtersToParams(next),
      replaceUrl,
      scroll: 'manual',
    });
  }

  onSortChange(value: string | number | null) {
    if (typeof value === 'string' && value !== this.filters().sort) this.update({ sort: value });
  }

  onSearchInput(value: string) {
    this.searchTyped.next(value);
  }

  toggleCategory(slug: string) {
    this.update({ category: toggleValue(this.filters().category, slug) });
  }

  toggleBundles() {
    this.update({ type: toggleValue(this.filters().type, BUNDLE_SLUG) });
  }

  showAll() {
    this.update({ category: [], type: this.filters().type.filter(t => t !== BUNDLE_SLUG) });
  }

  clearAll() {
    this.update({ search: '', category: [], type: [], format: [], min: null, max: null, available: false, promo: false });
  }

  goToPage(page: number, results: HTMLElement) {
    if (page < 1 || page > this.totalPages()) return;
    this.update({ page });
    results.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }
}
