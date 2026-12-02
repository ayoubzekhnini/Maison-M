import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatIcon } from '@angular/material/icon';
import { VINTED_PROFILE_URL } from '../../core/config/shop.config';
import { ShopService } from '../../core/services/shop-service';
import { Universes } from '../../shared/models/catalog';

/** Phrase d'accroche de chaque univers (les produits, eux, viennent de la base). */
const UNIVERSE_TEXTS: Record<string, string> = {
  corps: 'Gommer, purifier, nourrir : le cœur du rituel hammam.',
  cheveux: 'Argiles, poudres et huiles pour des cheveux soignés.',
  visage: 'Des gestes doux pour un teint frais et éclatant.',
  maquillage: 'La beauté traditionnelle marocaine, en couleur.',
};

@Component({
  selector: 'app-home',
  imports: [RouterLink, MatIcon, DecimalPipe],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class HomeComponent
{
  protected readonly vintedUrl = VINTED_PROFILE_URL;

  // Bandeau défilant
  ingredients = ["Huile d'argan", 'Rhassoul', 'Savon noir', 'Eau de rose', 'Poudre de Sidr', 'Nila', 'Tabrima', 'Gommage à la rose'];

  perks = [
    { icon: 'eco', title: '100 % naturel', text: 'Sans parabène ni silicone' },
    { icon: 'public', title: 'Fabriqué au Maroc', text: 'Savoir-faire artisanal' },
    { icon: 'storefront', title: 'Commande via Vinted', text: 'Paiement et protection acheteur Vinted' },
  ];

  protected readonly universeTexts = UNIVERSE_TEXTS;

  /** Chargé depuis la base : un produit ajouté, masqué ou supprimé se reflète automatiquement. */
  universes = signal<Universes | null>(null);
  universesFailed = signal(false);

  constructor()
  {
    inject(ShopService).getUniverses().subscribe({
      next: universes => this.universes.set(universes),
      error: () => this.universesFailed.set(true),
    });
  }

  // Valeurs de la marque (section À propos)
  values = [
    { icon: 'eco', title: '100 % naturel', text: 'Des formules simples, sans parabène ni silicone.' },
    { icon: 'verified', title: 'Authentique', text: 'Les grands classiques de la beauté marocaine.' },
    { icon: 'handshake', title: 'Artisanal', text: 'Façonné au Maroc, avec un savoir-faire transmis.' },
  ];

  ritual = [
    {
      title: 'Purifier',
      product: 'Savon noir',
      text: 'Appliqué sur peau humide, le savon noir à l\'huile d\'olive prépare la peau et ouvre les pores.',
      duration: '5 à 10 minutes de pause',
      tip: 'Laissez agir sur peau humide, puis massez avant de rincer à l\'eau tiède.',
      search: 'savon noir',
    },
    {
      title: 'Exfolier',
      product: 'Rhassoul & gommage à la rose',
      text: 'Gommez en douceur pour éliminer les impuretés et révéler une peau lisse et lumineuse.',
      duration: '5 à 10 minutes de massage',
      tip: 'Massez en mouvements circulaires, sans appuyer, en évitant le contour des yeux.',
      search: 'rhassoul',
    },
    {
      title: 'Sublimer',
      product: 'Huile d\'argan & eau de rose',
      text: 'Tonifiez avec l\'eau de rose puis nourrissez intensément avec quelques gouttes d\'argan.',
      duration: '2 minutes pour finir',
      tip: 'Appliquez sur peau encore légèrement humide pour mieux la nourrir.',
      search: 'argan',
    },
  ];

  // Conseils pour réussir son rituel à la maison
  ritualTips = [
    { icon: 'water_drop', title: 'Eau tiède', text: 'Ni trop chaude ni froide : la chaleur douce ouvre les pores en douceur.' },
    { icon: 'schedule', title: 'Prenez le temps', text: 'Comptez environ 30 minutes pour un rituel complet, sans vous presser.' },
    { icon: 'self_improvement', title: 'Créez l\'ambiance', text: 'Bougie, musique douce, serviette chaude : le hammam est aussi un état d\'esprit.' },
    { icon: 'spa', title: 'Hydratez après', text: 'Terminez toujours par un soin nourrissant pour sceller le rituel.' },
  ];
}
