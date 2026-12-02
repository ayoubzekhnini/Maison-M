import { Component, inject, OnInit } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { CONTACT_EMAIL, LEGAL, VINTED_PROFILE_URL } from '../../core/config/shop.config';

/** Mentions légales et politique de confidentialité. L'identité de l'éditeur se renseigne dans shop.config.ts. */
@Component({
  selector: 'app-legal',
  imports: [RouterLink],
  templateUrl: './legal.html',
})
export default class Legal implements OnInit {
  private meta = inject(Meta);

  protected readonly email = CONTACT_EMAIL;
  protected readonly vintedUrl = VINTED_PROFILE_URL;

  /** Seules les informations renseignées sont affichées : jamais de texte "à compléter" en public. */
  protected readonly publisher = [
    { label: 'Éditeur', value: LEGAL.publisherName },
    { label: 'Statut', value: LEGAL.legalStatus },
    { label: 'SIRET', value: LEGAL.registrationNumber },
    { label: 'Adresse', value: LEGAL.address },
    { label: 'Responsable de la publication', value: LEGAL.publicationDirector },
  ].filter(line => line.value);

  protected readonly host = [
    { label: 'Hébergeur', value: LEGAL.hostName },
    { label: 'Adresse', value: LEGAL.hostAddress },
    { label: 'Contact', value: LEGAL.hostContact },
  ].filter(line => line.value);

  ngOnInit(): void {
    this.meta.updateTag({ name: 'description', content: 'Mentions légales et politique de confidentialité du site Maison M.' });
  }
}
