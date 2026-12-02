import { Component, inject, OnInit } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { Meta } from '@angular/platform-browser';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

/** Cadre commun de l'administration : titre et onglets. */
@Component({
  selector: 'app-admin-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatIcon],
  template: `
    <section class="py-8">
      <p class="mb-1 text-xs font-medium uppercase tracking-[0.3em] text-accent-strong">Back-office</p>
      <h1 class="mb-5 font-display text-4xl font-medium text-ink">Administration</h1>

      <nav class="mb-6 flex gap-2" aria-label="Sections de l'administration">
        <a routerLink="/admin" class="chip chip-lg" routerLinkActive="chip-selected" [routerLinkActiveOptions]="{ exact: true }"
          ariaCurrentWhenActive="page">
          <mat-icon class="text-[18px]! w-[18px]! h-[18px]!">inventory_2</mat-icon> Produits
        </a>
        <a routerLink="/admin/stats" class="chip chip-lg" routerLinkActive="chip-selected" ariaCurrentWhenActive="page">
          <mat-icon class="text-[18px]! w-[18px]! h-[18px]!">bar_chart</mat-icon> Statistiques
        </a>
      </nav>

      <router-outlet />
    </section>
  `,
  styles: `
    .chip-selected {
      border-color: var(--theme-primary);
      background: var(--theme-primary);
      color: var(--theme-on-primary);
    }
  `,
})
export default class AdminShell implements OnInit {
  private meta = inject(Meta);

  ngOnInit(): void {
    // L'administration ne doit jamais apparaître dans les moteurs de recherche
    this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
  }
}
