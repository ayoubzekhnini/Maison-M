import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatIcon } from '@angular/material/icon';
import { Meta } from '@angular/platform-browser';
import { CONTACT_EMAIL, VINTED_PROFILE_URL } from '../../core/config/shop.config';
import { Snackbar } from '../../core/services/snackbar';
import { AppSelect } from '../../shared/components/app-select/app-select';
import { FAQ_GROUPS } from './faq.data';

const SUBJECTS = [
  'Conseil sur un produit',
  'Question avant achat',
  'Une commande Vinted',
  'Produit épuisé / réassort',
  'Partenariat / collaboration',
  'Autre demande',
];

/**
 * Contact sans serveur : le formulaire PRÉPARE un e-mail (messagerie, Gmail ou copie de l'adresse).
 * Rien n'est envoyé ni enregistré par le site : aucune donnée de visiteur n'est collectée.
 */
@Component({
  selector: 'app-contact',
  imports: [ReactiveFormsModule, MatIcon, AppSelect],
  templateUrl: './contact.html',
})
export default class ContactComponent implements OnInit {
  private fb = inject(FormBuilder);
  private snackbar = inject(Snackbar);
  private meta = inject(Meta);

  protected readonly email = CONTACT_EMAIL;
  protected readonly vintedUrl = VINTED_PROFILE_URL;
  protected readonly subjectOptions = SUBJECTS.map(s => ({ value: s, label: s }));
  protected readonly faqGroups = FAQ_GROUPS;

  form = this.fb.nonNullable.group({
    name: ['', [Validators.maxLength(80)]],
    subject: [SUBJECTS[0], [Validators.required]],
    message: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(1000)]],
  });

  /** Vrai après un clic sur « Préparer l'e-mail » : affiche les 3 façons de l'envoyer. */
  prepared = signal(false);

  ngOnInit(): void {
    this.meta.updateTag({
      name: 'description',
      content: 'Une question, un conseil ? Contactez Maison M par e-mail et consultez les réponses aux questions fréquentes.',
    });
  }

  private subjectLine(): string {
    return `[Maison M] ${this.form.controls.subject.value}`;
  }

  private body(): string {
    const { name, message } = this.form.getRawValue();
    return `${message.trim()}${name.trim() ? `\n\n— ${name.trim()}` : ''}`;
  }

  get mailtoHref(): string {
    return `mailto:${this.email}?subject=${encodeURIComponent(this.subjectLine())}&body=${encodeURIComponent(this.body())}`;
  }

  get gmailHref(): string {
    const params = new URLSearchParams({ view: 'cm', fs: '1', to: this.email, su: this.subjectLine(), body: this.body() });
    return `https://mail.google.com/mail/?${params.toString()}`;
  }

  prepare() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.prepared.set(true);
  }

  async copyEmail() {
    try {
      await navigator.clipboard.writeText(this.email);
      this.snackbar.success('Adresse e-mail copiée.');
    } catch {
      this.snackbar.error(`Copie impossible. Notre adresse : ${this.email}`);
    }
  }
}
