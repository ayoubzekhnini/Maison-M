import { Route } from '@angular/router';

// L'accès à ce groupe de routes est protégé par adminGuard (voir app.routes.ts).
export const adminRoutes: Route[] = [
  {
    path: '',
    loadComponent: () => import('./shell/admin-shell'),
    children: [
      { path: '', title: 'Mes produits — Maison M', loadComponent: () => import('./products/admin-products') },
      { path: 'stats', title: 'Statistiques — Maison M', loadComponent: () => import('./stats/admin-stats') },
    ],
  },
];
