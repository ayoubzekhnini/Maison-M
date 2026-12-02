import { Routes } from '@angular/router';
import { adminGuard } from './core/guards/admin-guard';
import { HomeComponent } from './features/home/home';

export const routes: Routes = [
  { path: '', component: HomeComponent, title: "Maison M — L'art des rituels marocains" },
  {
    path: 'shop',
    loadChildren: () => import('./features/shop/route').then(m => m.shopRoutes),
  },

  { path: 'contact', title: 'Contact & FAQ — Maison M', loadComponent: () => import('./features/contact/contact') },

  {
    path: 'mentions-legales',
    title: 'Mentions légales — Maison M',
    loadComponent: () => import('./features/legal/legal'),
  },

  // Espace administrateur : aucun lien public n'y mène. L'URL /admin/login n'est connue que de l'admin.
  { path: 'admin/login', title: 'Connexion', loadComponent: () => import('./features/admin/login/admin-login') },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadChildren: () => import('./features/admin/admin.routes').then(m => m.adminRoutes),
  },

  { path: 'not-found', title: 'Page introuvable', loadComponent: () => import('./shared/components/not-found/not-found') },
  { path: '**', redirectTo: 'not-found' },
];
