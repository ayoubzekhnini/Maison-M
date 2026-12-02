# Maison M — notes pour le développement

Vitrine de produits (la vente se fait sur Vinted). **Pas de panier, paiement, commande, compte client, Redis ni JWT** :
ne pas les réintroduire sans que ce soit demandé. Un seul utilisateur : l'admin, défini par la configuration
(`Admin:Email` + `Admin:PasswordHash`), sans table d'utilisateurs. Voir `README.md` et `SECURITY.md`.

## Architecture

- Base : **PostgreSQL** (Npgsql). Recherche avec `ILike` + `unaccent` ; SQL brut avec identifiants entre guillemets.
- Promotions : règles dans `Core/Entities/Pricing.cs` ; filtres et tris sur le prix affiché (`ProductQueries.CurrentPrice`) ;
  l'API publique masque les promotions non actives.
- Listes déroulantes : composant `app-select` (pas de `<select>` natif). Polices auto-hébergées : aucun service tiers.
- `client/` Angular 21 en SPA statique (pas de SSR). Appels API en chemin relatif `/api/` (proxy `proxy.conf.json` en dev,
  nginx en prod) : même origine, aucun CORS. Constantes publiques dans `src/app/core/config/shop.config.ts`.
- `API/` : `ProductsController` (public, lecture seule, cache de sortie « catalog » vidé à chaque écriture admin),
  `AdminAuthController` (login/logout/me), `AdminProductsController` (CRUD + images, `[Authorize(Policy="Admin")]`).
- Écritures `/api/*` : en-tête `X-Requested-With` obligatoire (`CsrfGuardMiddleware`, ajouté par `csrf-interceptor.ts`).
- Catalogue : `Product` ↔ `ProductCategory` plusieurs-à-plusieurs (table `ProductCategoryLinks`). Coffret = `ProductType`
  de slug `coffret` (pas une catégorie). Les slugs servent aux URL et aux filtres : ne pas les renommer à la légère.
- Boutique : les filtres vivent dans l'URL (`shared/models/shop-filters.ts`) ; naviguer avec `scroll: 'manual'`.
- Statistiques anonymes : `AnalyticsController` + `VisitTracker` (SQL atomique paramétré), page `/admin/stats`.
- Requêtes discrètes côté Angular : contexte `SKIP_LOADING` (sinon voile de chargement plein écran).
- Images : `wwwroot/images/products/` (seed) et `.../uploads/` (envois admin, ignoré par git). URLs renvoyées relatives (`/images/...`).
- Données de départ : `Infrastructure/Data/SeedData/*.json`, appliquées uniquement sur base vierge.

## Commandes

- API : `dotnet run --project API` ; hash du mot de passe : `dotnet run --project API -- hash-password`
- Client : `cd client; npm start` (http://localhost:4200) ; `npm run build`
- Migration : `dotnet ef migrations add <Nom> --project Infrastructure --startup-project API --output-dir Data/Migrations`
  (définir `ConnectionStrings__MaisonMVintedConnection`, `Admin__Email`, `Admin__PasswordHash` en variables d'environnement
  si les user-secrets sont vides)

## Pièges déjà rencontrés

- Les dates écrites en base doivent être en UTC (le convertisseur de `StoreContext` s'en charge).
- nginx : les préfixes `/api/` et `/images/products/` doivent rester en `^~`, sinon la règle des extensions les intercepte (404).
- Si l'API de l'utilisateur tourne (DLL Debug verrouillées), compiler avec `-c Release` ; ne pas arrêter son processus.
- Garder `inlineCritical: false` dans `angular.json` : sinon Angular génère un `onload` inline que la CSP de nginx bloque.
- Les paquets `@angular/*` ont des peer dependencies exactes : les mettre à jour tous ensemble (régénérer le lockfile).
- Les styles Material l'emportent sur la classe Tailwind `hidden` : masquer un élément `mat-button` via un conteneur.
- Ne jamais mettre `includeInactive` ou des données admin dans les endpoints publics en cache.
