import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { distinctUntilChanged, filter, map } from 'rxjs';
import { API_URL } from '../config/shop.config';
import { SKIP_ERROR_TOAST } from '../contexts/skip-error-toast';
import { SKIP_LOADING } from '../contexts/skip-loading';
import { AdminAuthService } from './admin-auth-service';

/**
 * Mesure d'audience anonyme : une requête par page visitée, sans cookie ni identifiant.
 * Rien n'est compté pour l'administrateur, ni si le navigateur demande à ne pas être suivi.
 * (L'API applique les mêmes règles de son côté.)
 */
@Injectable({ providedIn: 'root' })
export class AnalyticsService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private auth = inject(AdminAuthService);

  start() {
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        // Changer un filtre ou une ancre n'est pas une nouvelle page
        map(e => e.urlAfterRedirects.split(/[?#]/)[0]),
        distinctUntilChanged()
      )
      .subscribe(path => this.track(path));
  }

  private track(path: string) {
    const nav = navigator as Navigator & { globalPrivacyControl?: boolean };
    if (path.startsWith('/admin') || this.auth.isAdmin() || nav.doNotTrack === '1' || nav.globalPrivacyControl) return;

    const product = /^\/shop\/(\d{1,9})$/.exec(path);
    const context = new HttpContext().set(SKIP_LOADING, true).set(SKIP_ERROR_TOAST, true);
    this.http
      .post(`${API_URL}analytics/view`, { productId: product ? Number(product[1]) : null }, { context })
      .subscribe({ error: () => {} }); // une statistique perdue n'a aucune importance
  }
}
