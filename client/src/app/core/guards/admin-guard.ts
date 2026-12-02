import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AdminAuthService } from '../services/admin-auth-service';

/**
 * Réserve /admin à l'administrateur connecté : la session est vérifiée auprès de l'API à chaque
 * entrée dans l'espace admin. Sinon, redirection vers la page de connexion.
 *
 * Ce garde n'est qu'un confort d'interface : même contourné, l'API refuse (401) toute action admin.
 */
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AdminAuthService);
  const router = inject(Router);

  return auth.check().pipe(map(valid => (valid ? true : router.createUrlTree(['/admin/login']))));
};
