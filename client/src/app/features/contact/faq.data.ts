export interface FaqItem {
  question: string;
  /** Paragraphes de la réponse (texte simple, jamais de HTML). */
  answer: string[];
}

export interface FaqGroup {
  title: string;
  icon: string;
  items: FaqItem[];
}

/**
 * Questions fréquentes. Texte à relire et adapter à votre réalité (délais, conditionnement, composition…).
 * Les réponses sur la livraison et les retours renvoient volontairement aux règles de Vinted, qui gère la vente.
 */
export const FAQ_GROUPS: FaqGroup[] = [
  {
    title: 'Commander sur Vinted',
    icon: 'storefront',
    items: [
      {
        question: 'Pourquoi la commande se fait-elle sur Vinted ?',
        answer: [
          'Notre boutique est hébergée sur Vinted. Vous bénéficiez ainsi de la protection acheteur, du paiement sécurisé et du suivi de colis de la plateforme. Ce site est notre vitrine : il présente nos soins, nos conseils et nos produits.',
        ],
      },
      {
        question: 'Comment passer commande ?',
        answer: [
          'Ouvrez la fiche du produit qui vous plaît, puis cliquez sur « Acheter sur Vinted » : vous arrivez directement sur l’annonce. Vous pouvez aussi parcourir toute la boutique depuis le bouton « Commander sur Vinted » en haut de page.',
          'Un compte Vinted gratuit est nécessaire pour finaliser l’achat.',
        ],
      },
      {
        question: 'Quels sont les modes et les frais de livraison ?',
        answer: [
          'Les modes de livraison (point relais, domicile…) et leurs tarifs sont affichés par Vinted au moment de la commande, selon votre adresse. Ils ne dépendent pas de ce site.',
        ],
      },
      {
        question: 'Puis-je acheter plusieurs produits en une fois ?',
        answer: [
          'Oui. Vinted permet de regrouper plusieurs articles d’un même vendeur dans un seul envoi, ce qui peut réduire les frais de port. Ajoutez les articles souhaités à votre panier Vinted, ou écrivez-nous pour qu’on vous guide.',
        ],
      },
      {
        question: 'J’ai un problème avec ma commande, que faire ?',
        answer: [
          'Utilisez d’abord le dispositif de protection acheteur de Vinted depuis le détail de votre commande, dans les délais indiqués par la plateforme. Vous pouvez aussi nous écrire en précisant votre pseudo Vinted : nous ferons le maximum pour vous aider.',
        ],
      },
    ],
  },
  {
    title: 'Nos produits',
    icon: 'spa',
    items: [
      {
        question: 'Les produits sont-ils naturels ?',
        answer: [
          'Nos soins s’inspirent des recettes traditionnelles marocaines et sont composés d’ingrédients naturels. Pour connaître la composition précise d’un produit (ingrédients, origine), écrivez-nous avant d’acheter : nous vous répondrons en détail.',
        ],
      },
      {
        question: 'Conviennent-ils à tous les types de peau ?',
        answer: [
          'Un produit naturel n’est pas forcément adapté à toutes les peaux. Avant la première utilisation, faites un test sur une petite zone (pli du coude) et attendez 24 heures.',
          'En cas de peau très sensible, d’allergie connue, de grossesse ou de problème de peau, demandez l’avis d’un professionnel de santé avant utilisation. Ces conseils ne remplacent pas un avis médical.',
        ],
      },
      {
        question: 'Comment conserver mes produits ?',
        answer: [
          'À l’abri de la chaleur et de la lumière, bien refermés, et avec des mains ou des accessoires secs pour les poudres et les argiles. Évitez d’y faire entrer de l’eau.',
        ],
      },
      {
        question: 'Un produit est marqué « Épuisé » : que faire ?',
        answer: [
          'Nos quantités sont limitées. Écrivez-nous : nous vous indiquerons si un réassort est prévu.',
        ],
      },
    ],
  },
  {
    title: 'Conseils d’utilisation',
    icon: 'self_improvement',
    items: [
      {
        question: 'Dans quel ordre utiliser les produits du hammam ?',
        answer: [
          'Le rituel se déroule en trois temps : purifier la peau avec le savon noir sur peau humide, exfolier en douceur (gant kessa, rhassoul ou gommage), puis sublimer avec l’eau de rose et quelques gouttes d’huile d’argan.',
          'Retrouvez le détail de chaque étape dans la section « Le rituel » de l’accueil.',
        ],
      },
      {
        question: 'À quelle fréquence faire le rituel complet ?',
        answer: [
          'Un rituel complet par semaine environ suffit pour la plupart des peaux. Écoutez la vôtre : si elle tiraille ou rougit, espacez les séances, et terminez toujours par un soin hydratant.',
        ],
      },
      {
        question: 'Ce site collecte-t-il mes données personnelles ?',
        answer: [
          'Aucun compte, aucun cookie publicitaire et aucun suivi. Nous comptons seulement, de façon anonyme, le nombre de visites et les produits consultés : votre adresse IP n’est pas enregistrée, et l’empreinte technique qui évite de vous compter deux fois dans la journée est effacée ensuite.',
          'Si votre navigateur demande à ne pas être suivi (« Do Not Track » ou « Global Privacy Control »), votre visite n’est pas comptée.',
        ],
      },
      {
        question: 'Vous ne trouvez pas la réponse à votre question ?',
        answer: ['Écrivez-nous depuis le formulaire ci-dessus : nous répondons avec plaisir à toutes les demandes, y compris les conseils personnalisés.'],
      },
    ],
  },
];
