import { HttpInterceptorFn } from '@angular/common/http';

/**
 * Ajoute l'en-tête "X-Requested-With" aux requêtes qui modifient des données.
 * L'API refuse toute requête d'écriture sans cet en-tête (protection CSRF en profondeur) :
 * un site tiers ne peut pas l'ajouter à une requête vers notre API.
 */
export const csrfInterceptor: HttpInterceptorFn = (req, next) =>
  ['GET', 'HEAD', 'OPTIONS'].includes(req.method)
    ? next(req)
    : next(req.clone({ setHeaders: { 'X-Requested-With': 'XMLHttpRequest' } }));
