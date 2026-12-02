import { Component, computed, input, output } from '@angular/core';
import { Facets } from '../../../shared/models/catalog';
import { ShopFilters, toggleValue } from '../../../shared/models/shop-filters';

interface PricePreset {
  label: string;
  min: number | null;
  max: number | null;
}

const PRICE_PRESETS: PricePreset[] = [
  { label: 'Tous les prix', min: null, max: null },
  { label: 'Jusqu’à 10 €', min: null, max: 10 },
  { label: 'De 10 € à 20 €', min: 10, max: 20 },
  { label: 'Plus de 20 €', min: 20, max: null },
];

/**
 * Groupes de filtres (disponibilité, type, format, prix), affichés dans la barre latérale (ordinateur)
 * et dans le tiroir (téléphone). De vraies cases à cocher : utilisables au clavier et au lecteur d'écran.
 * Chaque changement est appliqué tout de suite.
 */
@Component({
  selector: 'app-filter-panel',
  templateUrl: './filter-panel.html',
})
export class FilterPanel {
  facets = input.required<Facets>();
  filters = input.required<ShopFilters>();
  /** Distingue les identifiants HTML des deux exemplaires du panneau. */
  idPrefix = input.required<string>();

  changed = output<Partial<ShopFilters>>();

  protected readonly pricePresets = PRICE_PRESETS;

  /** Le préréglage correspondant aux bornes actuelles, s'il y en a un. */
  activePreset = computed(() => PRICE_PRESETS.findIndex(p => p.min === this.filters().min && p.max === this.filters().max));

  toggle(group: 'type' | 'format', value: string) {
    this.changed.emit({ [group]: toggleValue(this.filters()[group], value) });
  }

  setPreset(preset: PricePreset) {
    this.changed.emit({ min: preset.min, max: preset.max });
  }

  applyRange(event: Event, min: string, max: string) {
    event.preventDefault();
    let low = this.parse(min);
    let high = this.parse(max);
    // Bornes inversées : on les remet dans l'ordre plutôt que d'afficher "aucun résultat"
    if (low !== null && high !== null && low > high) [low, high] = [high, low];
    this.changed.emit({ min: low, max: high });
  }

  private parse(value: string): number | null {
    const n = Number(value.replace(',', '.'));
    return value.trim() !== '' && Number.isFinite(n) && n >= 0 ? n : null;
  }
}
