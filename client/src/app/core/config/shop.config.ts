/**
 * Configuration publique du site. Rien de secret ici : tout ce fichier est visible dans le navigateur.
 *
 * L'API est toujours appelée en chemin relatif ("/api/") : en production c'est nginx qui la
 * transmet au serveur, en développement c'est le proxy d'Angular (proxy.conf.json).
 * Le navigateur ne parle donc qu'à UNE origine : pas de CORS, cookie d'administration SameSite=Strict.
 */
export const API_URL = '/api/';

/** Boutique Vinted : les clients y passent commande et paient. */
export const VINTED_PROFILE_URL = 'https://www.vinted.fr/member/3164773809';

/** Un produit est affiché "Nouveau" pendant ce nombre de jours après sa création. */
export const NEW_PRODUCT_DAYS = 30;

/** E-mail professionnel : questions, conseils, produits épuisés… (aucune donnée n'est stockée par le site). */
export const CONTACT_EMAIL = 'Maison.m.skin@gmail.com';

/**
 * Mentions légales (obligatoires pour un site professionnel en France) : À REMPLIR AVANT LA MISE EN LIGNE.
 * Les champs vides ne sont pas affichés sur la page /mentions-legales.
 */
export const LEGAL = {
  publisherName: '', // nom et prénom, ou raison sociale
  legalStatus: '', // ex : "Micro-entreprise", "SAS au capital de …"
  registrationNumber: '', // SIRET
  address: '',
  publicationDirector: '',
  hostName: '', // hébergeur du site
  hostAddress: '',
  hostContact: '', // téléphone ou site de l'hébergeur
};
