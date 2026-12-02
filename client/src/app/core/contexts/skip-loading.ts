import { HttpContextToken } from '@angular/common/http';

/** Requêtes discrètes : pas de voile de chargement plein écran (filtres, statistiques…). */
export const SKIP_LOADING = new HttpContextToken<boolean>(() => false);
