# Maison M — Sécurité et secrets

Le site est une **vitrine** : les visiteurs ne se connectent jamais, ne laissent aucune donnée et ne paient rien
(la commande se fait sur Vinted). Un seul compte existe : **l'administrateur**.

Aucun secret n'est dans le code ni dans `appsettings*.json`. L'API **refuse de démarrer** s'il manque une valeur.

## Secrets à fournir

| Clé | Rôle |
|---|---|
| `ConnectionStrings:MaisonMVintedConnection` | Connexion à la base PostgreSQL |
| `Admin:Email` | Identifiant de l'administrateur |
| `Admin:PasswordHash` | **Hash** du mot de passe (jamais le mot de passe en clair) |

C'est tout : plus de Redis, plus de clé JWT, plus de compte de départ à créer.

### Développement (user-secrets, stockés hors du projet)

```powershell
dotnet user-secrets set "ConnectionStrings:MaisonMVintedConnection" "Host=localhost;Port=5432;Database=maisonm;Username=maisonm;Password=..." --project API

# 1) générer le hash (saisie masquée, 12 caractères minimum — une phrase de passe longue est idéale)
dotnet run --project API -- hash-password

# 2) enregistrer l'identifiant et le hash affiché
dotnet user-secrets set "Admin:Email" "vous@exemple.fr" --project API
dotnet user-secrets set "Admin:PasswordHash" "v1.210000...." --project API

dotnet user-secrets list --project API
```

La base est **créée et migrée automatiquement** au premier démarrage de l'API.

### Production (variables d'environnement ou `.env` avec Docker Compose)

Voir `.env.example`. Les mêmes clés s'écrivent avec `__` : `ConnectionStrings__MaisonMVintedConnection`,
`Admin__Email`, `Admin__PasswordHash`.

**Changer le mot de passe** : relancer `hash-password`, remplacer `Admin:PasswordHash`, redémarrer l'API.
Toutes les sessions ouvertes sont alors déconnectées automatiquement.

## Comment l'administrateur est protégé

| Mesure | Détail |
|---|---|
| Pas de table d'utilisateurs | Aucun compte à attaquer, ni inscription, ni « mot de passe oublié » |
| Mot de passe haché | PBKDF2-SHA512, 210 000 itérations, sel aléatoire, comparaison en temps constant |
| Anti force brute | 5 essais / 15 min / IP côté API, 10 / min côté nginx, délai aléatoire à chaque échec |
| Message unique | « Identifiants incorrects » : on ne révèle pas si c'est l'identifiant ou le mot de passe |
| Cookie de session | `HttpOnly` (illisible en JavaScript), `Secure`, `SameSite=Strict`, préfixe `__Host-` en production, 4 h |
| CSRF | Cookie `SameSite=Strict` **et** en-tête obligatoire `X-Requested-With` sur toute écriture |
| Même origine | Le navigateur ne parle qu'à une origine (nginx / proxy Angular) : **pas de CORS** à ouvrir |
| Sessions révoquées | Changer le hash du mot de passe invalide toutes les sessions |
| Page de connexion discrète | `/admin/login` n'est lié nulle part sur le site et exclu de Google (`robots.txt`, `noindex`) |
| Autorisation côté serveur | Chaque endpoint d'administration exige la session (`[Authorize]`) ; le garde Angular n'est qu'un confort |

## Autres protections

- **Envoi d'images** : le type réel est vérifié par les premiers octets (JPEG / PNG / WebP), 5 Mo max, 8 images max,
  nom de fichier généré (GUID, aucun chemin client utilisé), suppression limitée au dossier d'envoi.
- **Lien Vinted d'un produit** : uniquement `https://…vinted.fr` (pas de `javascript:` ni d'autre domaine).
- **Corps de requête** : 1 Mo par défaut ; seuls les envois d'images montent à ~41 Mo.
- **Limite générale** : 300 requêtes / minute / IP.
- **En-têtes** : CSP stricte, `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`,
  HSTS en production, en-tête `Server` masqué.
- **Erreurs** : aucune trace technique envoyée au navigateur en production.
- **Swagger** supprimé ; aucun endpoint de test.
- **Conteneurs** : API et nginx sans droits root, système de fichiers de l'API en lecture seule, `no-new-privileges`,
  base et API non exposées sur Internet.
- **Dépendances** : aucune vulnérabilité connue (`dotnet list package --vulnerable`, `npm audit --omit=dev`).
- **Aucun service tiers** chez les visiteurs : polices et images servies par le site (CSP limitée à `'self'`).

## Mesure d'audience (vie privée)

- Aucun cookie, aucune adresse IP enregistrée en base, aucun identifiant durable : uniquement des compteurs journaliers.
- Les journaux techniques (nginx, Caddy) contiennent des adresses IP : ils sont limités en taille et écrasés automatiquement.
  C'est indiqué sur la page « Mentions légales & confidentialité ».
- Pour compter un visiteur une fois par jour : empreinte HMAC (IP + navigateur) avec un sel aléatoire quotidien. Empreintes et
  sel sont effacés à la première visite d'un jour suivant.
- Ne sont pas comptés : administrateur connecté, robots courants, « Do Not Track » et « Global Privacy Control ».
- Les chiffres sont indicatifs : l'endpoint public est limité à 60 requêtes / minute / IP, mais un script déterminé peut les gonfler.
- Si vous ajoutez un jour un outil tiers (Google Analytics…), un bandeau de consentement deviendra nécessaire.

## Avant la mise en ligne

1. **HTTPS** : fourni par Caddy avec `docker-compose.prod.yml` (certificat automatique et HSTS).
2. Mot de passe admin long (phrase de passe) et **unique** ; mot de passe PostgreSQL long et aléatoire.
3. Remplir les mentions légales (`LEGAL` dans `shop.config.ts`).
4. Pare-feu du serveur : n'ouvrir que 22 (SSH par clé), 80 et 443 ; mises à jour automatiques du système.
5. **Sauvegardes** quotidiennes (`deploy/sauvegarde.sh`), copiées hors du serveur, et une restauration testée une fois.
6. Ne jamais publier les ports de la base ou de l'API.
7. Derrière Cloudflare : ajouter ses plages d'adresses à `set_real_ip_from` (nginx) et aux `trusted_proxies` de Caddy,
   sinon les visiteurs partagent les mêmes limites de requêtes.
8. La base du conteneur utilise un compte propriétaire dédié (`maisonm`) ; avec une base managée, exiger SSL.

## Limites connues

- Une session volée (cookie) reste valide jusqu'à expiration (4 h) ou changement du mot de passe : il n'y a pas de liste de
  révocation côté serveur. Se déconnecter en fin de session et changer le mot de passe en cas de doute.
- Pas de double authentification (2FA). Si l'administration devenait plus exposée, ajouter un TOTP serait la prochaine étape.
