import { Component, forwardRef, input, model, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatOption, MatSelect } from '@angular/material/select';

export interface SelectOption {
  value: string | number;
  label: string;
}

/**
 * Liste déroulante aux couleurs du site (la liste ouverte d'un <select> natif ne peut pas être stylée).
 * Basée sur Angular Material : clavier, saisie rapide et lecteurs d'écran sont pris en charge.
 * Utilisable avec un formulaire (formControlName) ou avec [value] / (valueChange).
 * Apparence : classes .app-select et .app-select-panel dans styles.scss.
 */
@Component({
  selector: 'app-select',
  imports: [MatSelect, MatOption],
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => AppSelect), multi: true }],
  template: `
    <mat-select class="app-select" panelClass="app-select-panel" disableOptionCentering [class.app-select-invalid]="invalid()"
      [value]="value()" [disabled]="disabled()" [placeholder]="placeholder()" [aria-label]="label()"
      (selectionChange)="pick($event.value)" (closed)="onTouched()">
      @for (option of options(); track option.value) {
      <mat-option [value]="option.value">{{ option.label }}</mat-option>
      }
    </mat-select>
  `,
  host: { class: 'block' },
})
export class AppSelect implements ControlValueAccessor {
  options = input.required<readonly SelectOption[]>();
  /** Nom lu par les lecteurs d'écran. */
  label = input.required<string>();
  placeholder = input('Choisir…');
  invalid = input(false);
  value = model<string | number | null>(null);

  disabled = signal(false);

  private onChange: (value: string | number | null) => void = () => {};
  onTouched: () => void = () => {};

  pick(value: string | number) {
    this.value.set(value);
    this.onChange(value);
  }

  writeValue(value: string | number | null): void {
    this.value.set(value);
  }

  registerOnChange(fn: (value: string | number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }
}
