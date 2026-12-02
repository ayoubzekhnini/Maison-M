import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SKIP_ERROR_TOAST } from '../contexts/skip-error-toast';
import { AdminAuthService } from '../services/admin-auth-service';
import { Snackbar } from '../services/snackbar';

/**
 * Gestion centralisée des erreurs HTTP.
 *  - 400 : les messages de validation de l'API sont relancés (affichés dans les formulaires)
 *  - 401 : session admin expirée -> retour à la connexion
 *  - 404 : page "introuvable" pour les ressources publiques
 *  - 429 : trop de requêtes
 *  - 5xx / réseau : message générique (jamais de détail technique)
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const snackbar = inject(Snackbar);
  const router = inject(Router);
  const auth = inject(AdminAuthService);
  const skipToast = req.context.get(SKIP_ERROR_TOAST);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      if (skipToast) return throwError(() => err);

      switch (err.status) {
        case 0:
          snackbar.error('Connexion impossible. Vérifiez votre réseau puis réessayez.');
          break;
        case 400: {
          const errors: unknown = err.error?.errors;
          if (Array.isArray(errors) && errors.length > 0) return throwError(() => errors as string[]);
          snackbar.error(err.error?.message ?? 'Requête invalide.');
          break;
        }
        case 401:
          if (auth.isAdmin()) {
            auth.clear();
            snackbar.error('Session expirée : reconnectez-vous.');
            router.navigateByUrl('/admin/login');
          }
          break;
        case 404:
          // Les ressources admin introuvables sont gérées par leur écran
          if (!req.url.includes('/admin/')) router.navigateByUrl('/not-found', { replaceUrl: true });
          break;
        case 429:
          snackbar.error('Trop de tentatives. Patientez quelques minutes puis réessayez.');
          break;
        default:
          if (err.status >= 500) snackbar.error('Une erreur est survenue. Réessayez dans un instant.');
      }

      return throwError(() => err);
    })
  );
};
