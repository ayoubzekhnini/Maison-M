# Maison M — vitrine des produits

Site vitrine : accueil, catalogue filtrable, fiche produit, FAQ et contact. Les ventes se font sur **Vinted**.
Il n'y a **ni panier, ni paiement, ni compte client**. Un seul compte : l'administrateur (`/admin`).

| Dossier | Contenu |
|---|---|
| `client/` | Site Angular 21 (Tailwind + Angular Material), servi en statique par nginx |
| `API/` | API ASP.NET Core 10 : catalogue public, administration, statistiques, sitemap |
| `Core/` | Entités et règles métier |
| `Infrastructure/` | EF Core / PostgreSQL, migrations, données de départ, stockage des images |
| `deploy/` | Caddy (HTTPS) et script de sauvegarde |
| `design-sources/` | Photos d'origine non publiées |

## Développer en local

Prérequis : .NET 10 SDK, Node 22+, et **PostgreSQL**, au choix :

- **avec Docker Desktop** (rien d'autre à installer) :

  ```powershell
  docker compose --env-file .env.demo -f docker-compose.yml -f docker-compose.local.yml up -d db
  ```

  Chaîne de connexion : `Host=localhost;Port=5432;Database=maisonm;Username=maisonm;Password=demo-postgres-2026`
- **ou installé sur Windows** (installateur sur postgresql.org, avec pgAdmin) :
  `Host=localhost;Port=5432;Database=maisonm;Username=postgres;Password=VOTRE_MOT_DE_PASSE`

Puis :

1. **Secrets** (une seule fois, voir [SECURITY.md](SECURITY.md)) :

   ```powershell
   dotnet user-secrets set "ConnectionStrings:MaisonMVintedConnection" "Host=localhost;Port=5432;Database=maisonm;Username=maisonm;Password=demo-postgres-2026" --project API
   ```

2. **API** (crée la base, applique la migration, ajoute les produits d'exemple) : `dotnet run --project API`
3. **Site** : `cd client`, `npm install`, `npm start` → http://localhost:4200 (admin : `/admin/login`)

Pour consulter la base : pgAdmin ou DBeaver, avec les mêmes paramètres (SSMS ne gère pas PostgreSQL).

## Tester avec Docker seulement

```powershell
docker compose --env-file .env.demo -f docker-compose.yml -f docker-compose.local.yml up -d --build
```

- Site : http://localhost:8080 — Admin : http://localhost:8080/admin/login — `admin@demo.local` / `demo-maisonm-2026`
- Arrêt : `docker compose down` ; remise à zéro complète : `docker compose down -v`
- `.env.demo` : identifiants de démonstration, **jamais en production**.
- Envoyer le projet à quelqu'un : `.\creer-archive.ps1` (zip sans secrets ni dépendances).

## Mettre en ligne

Il faut un serveur (VPS) avec Docker et un **disque persistant** (les photos y sont stockées), plus un nom de domaine.
Les hébergements au disque éphémère effaceraient les photos à chaque redéploiement.

1. Faire pointer le domaine (DNS) vers le serveur ; ouvrir les ports 80 et 443 uniquement.
2. Copier le projet, puis `cp .env.example .env` et remplir **toutes** les valeurs.
3. Remplir les **mentions légales** : `client/src/app/core/config/shop.config.ts` (`LEGAL`).
4. Vérifier au même endroit le lien Vinted (`VINTED_PROFILE_URL`) et l'e-mail.
5. Lancer :

   ```sh
   docker compose -f docker-compose.yml -f docker-compose.prod.yml up -d --build
   ```

6. Vérifier : `https://votre-domaine/health` répond `ok`, connexion à `/admin/login`, photos visibles.
7. Planifier les sauvegardes : `deploy/sauvegarde.sh` (instructions dans le fichier) et les copier hors du serveur.
8. Déclarer `https://votre-domaine/sitemap.xml` dans Google Search Console.

Mise à jour : copier la nouvelle version puis relancer la même commande (les données restent dans les volumes).

**Base managée** (Neon, Supabase, hébergeur…) au lieu du conteneur `db` : remplacer la chaîne de connexion par
`Host=…;Database=…;Username=…;Password=…;SSL Mode=Require`. L'extension `unaccent` doit être autorisée.

## Catalogue

- **4 catégories** (Corps, Cheveux, Visage, Maquillage), plusieurs par produit.
- **Coffrets** : type de produit « Coffret » ; raccourci et section dédiés dès qu'il en existe un.
- **Format** (`60 ml`, `100 g`) : facultatif, alimente le filtre.
- **Promotions** : pourcentage (1 à 90) avec dates facultatives. Étiquette « Promo », ancien prix barré et filtre dédié
  tant que la promotion est en cours (jusqu'à 1 minute de décalage à cause du cache). Pensez à ajuster le prix sur Vinted.
- **Accueil « Nos univers »** : 3 produits maximum par catégorie, disponibles et récents d'abord.

## Statistiques

Administration → « Statistiques ». Mesure anonyme sans cookie (voir [SECURITY.md](SECURITY.md)).

## Base de données

Après modification d'une entité :

```powershell
dotnet ef migrations add NomDeLaMigration --project Infrastructure --startup-project API --output-dir Data/Migrations
```

L'API applique les migrations au démarrage. Les produits d'exemple ne sont ajoutés que sur une base vierge.
L'ancienne base SQL Server n'est plus utilisée.
