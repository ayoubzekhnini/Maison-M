import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { API_URL } from '../config/shop.config';
import { SKIP_ERROR_TOAST } from '../contexts/skip-error-toast';

const HINT_KEY = 'maisonm_admin';

/**
 * Session de l'unique administrateur.
 *
 * Il n'y a AUCUN compte visiteur. Le cookie de session est HttpOnly : le navigateur (et donc ce code)
 * ne peut pas le lire. On mémorise seulement un indice "admin déjà connecté" dans localStorage pour
 * éviter qu'un simple visiteur déclenche un appel d'authentification inutile (401) à chaque page.
 * Ce n'est qu'un confort d'interface : la vraie protection est côté API (cookie + [Authorize]).
 */
@Injectable({ providedIn: 'root' })
export class AdminAuthService {
  private http = inject(HttpClient);

  /** Faux tant que la session n'a pas été confirmée par l'API. */
  readonly isAdmin = signal(false);

  constructor() {
    // Appareil déjà utilisé par l'admin : on affiche le lien « Administration » et on confirme auprès de l'API.
    // Un simple visiteur (pas d'indice) ne déclenche aucun appel.
    if (this.readHint()) {
      this.isAdmin.set(true);
      this.check().subscribe();
    }
  }

  login(email: string, password: string): Observable<void> {
    return this.http
      .post(`${API_URL}admin/login`, { email, password }, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) })
      .pipe(
        tap(() => {
          this.isAdmin.set(true);
          this.writeHint(true);
        }),
        map(() => void 0)
      );
  }

  logout(): Observable<void> {
    return this.http.post(`${API_URL}admin/logout`, {}).pipe(
      catchError(() => of(null)),
      tap(() => this.clear()),
      map(() => void 0)
    );
  }

  /** Demande à l'API si la session est (encore) valide. */
  check(): Observable<boolean> {
    return this.http.get(`${API_URL}admin/me`, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) }).pipe(
      map(() => true),
      catchError(() => of(false)),
      tap(valid => {
        this.isAdmin.set(valid);
        this.writeHint(valid);
      })
    );
  }

  /** Session expirée ou refusée par l'API. */
  clear() {
    this.isAdmin.set(false);
    this.writeHint(false);
  }

  private readHint(): boolean {
    try {
      return localStorage.getItem(HINT_KEY) === '1';
    } catch {
      return false;
    }
  }

  private writeHint(value: boolean) {
    try {
      if (value) localStorage.setItem(HINT_KEY, '1');
      else localStorage.removeItem(HINT_KEY);
    } catch {
      /* navigation privée / stockage bloqué : sans importance */
    }
  }
}
