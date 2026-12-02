import { CurrencyPipe } from '@angular/common';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AdminProductService, ProductFields } from '../../../../core/services/admin-product-service';
import { Snackbar } from '../../../../core/services/snackbar';
import { AppSelect } from '../../../../shared/components/app-select/app-select';
import { optimizeImage } from '../../../../core/utils/image-optimizer';
import { BUNDLE_SLUG } from '../../../../shared/models/catalog';
import { Product, ProductImage, RefItem } from '../../../../shared/models/product';

/** Mêmes limites que l'API (ImageFileValidator) : on prévient l'utilisateur avant l'envoi. */
const MAX_IMAGES = 8;
const MAX_FILE_SIZE = 5 * 1024 * 1024;
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

/** Données passées à l'ouverture : sans produit = création, avec produit = modification. */
export interface ProductFormDialogData {
  product?: Product;
}

interface SelectedImage {
  file: File;
  previewUrl: string;
}

/** Promotion : pourcentage obligatoire si la case est cochée, fin après début. */
function discountValidator(group: AbstractControl): ValidationErrors | null {
  if (!group.get('hasDiscount')?.value) return null;
  const percentage = group.get('discountPercentage')?.value;
  const start = group.get('discountStartsAt')?.value;
  const end = group.get('discountEndsAt')?.value;
  const errors: ValidationErrors = {};
  if (percentage == null || percentage < 1 || percentage > 90) errors['discountPercentage'] = true;
  if (start && end && new Date(end) <= new Date(start)) errors['discountPeriod'] = true;
  return Object.keys(errors).length ? errors : null;
}

/** ISO UTC de l'API <-> valeur d'un champ date et heure (heure locale du navigateur). */
function toLocalInput(iso: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

function fromLocalInput(value: string): string | null {
  return value ? new Date(value).toISOString() : null;
}

/** Même règle que l'API : https uniquement, domaine vinted.fr (le lien devient un bouton public). */
function vintedUrlValidator(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '').trim();
  if (!value) return null;
  try {
    const url = new URL(value);
    const hostOk = url.hostname === 'vinted.fr' || url.hostname.endsWith('.vinted.fr');
    return url.protocol === 'https:' && hostOk && !url.username ? null : { vintedUrl: true };
  } catch {
    return { vintedUrl: true };
  }
}

@Component({
  selector: 'app-product-form-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule, AppSelect, CurrencyPipe],
  templateUrl: './product-form-dialog.html',
})
export class ProductFormDialog implements OnInit {
  private fb = inject(FormBuilder);
  private dialogRef = inject(MatDialogRef<ProductFormDialog, Product | undefined>);
  private adminProductService = inject(AdminProductService);
  private snackbar = inject(Snackbar);
  private data = inject<ProductFormDialogData | null>(MAT_DIALOG_DATA, { optional: true });

  readonly maxImages = MAX_IMAGES;
  readonly isEdit = !!this.data?.product;

  categories = signal<RefItem[]>([]);
  types = signal<RefItem[]>([]);
  /** Formats déjà utilisés : suggérés pour éviter "60ml" / "60 ml" en double. */
  knownFormats = signal<string[]>([]);
  serverErrors = signal<string[]>([]);
  imageErrors = signal<string[]>([]);
  isSubmitting = signal(false);
  /** Vrai pendant la réduction des photos choisies. */
  isProcessing = signal(false);

  // ---- Création : fichiers choisis localement, envoyés avec le formulaire ----
  newImages = signal<SelectedImage[]>([]);
  mainImageIndex = signal(0);

  // ---- Modification : état réel du produit renvoyé par l'API après chaque action ----
  product = signal<Product | null>(this.data?.product ?? null);
  imageBusy = signal(false);
  /** Vrai si une action a déjà été enregistrée (images) : la liste devra être rechargée. */
  private changed = false;

  imageCount = computed(() => (this.isEdit ? this.product()?.images.length ?? 0 : this.newImages().length));

  form = this.fb.nonNullable.group(
    {
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(5000)]],
    price: [0, [Validators.required, Validators.min(0.01), Validators.max(100000)]],
    productTypeId: [0, [Validators.required, Validators.min(1)]],
    categoryIds: [[] as number[], [Validators.required, Validators.minLength(1)]],
    format: ['', [Validators.maxLength(30)]],
    vintedUrl: ['', [Validators.maxLength(500), vintedUrlValidator]],
    isActive: [true],
    isSoldOut: [false],
    hasDiscount: [false],
    discountPercentage: [null as number | null],
    discountStartsAt: [''],
    discountEndsAt: [''],
    },
    { validators: discountValidator }
  );

  private formValues = toSignal(this.form.valueChanges, { initialValue: this.form.getRawValue() });

  /** Aperçu du prix remisé pendant la saisie (même arrondi que l'API). */
  previewPrice = computed(() => {
    const v = this.formValues();
    if (!v.hasDiscount || !v.discountPercentage || !v.price) return null;
    return Math.round(v.price * (100 - v.discountPercentage)) / 100;
  });

  typeOptions = computed(() => this.types().map(t => ({ value: t.id, label: t.name })));

  constructor() {
    inject(DestroyRef).onDestroy(() => this.newImages().forEach(i => URL.revokeObjectURL(i.previewUrl)));
  }

  ngOnInit(): void {
    this.adminProductService.getCategories().subscribe(c => this.categories.set(c));
    this.adminProductService.getTypes().subscribe(t => this.types.set(t));
    this.adminProductService.getFilters().subscribe(f => this.knownFormats.set(f.formats.map(x => x.value)));
    if (this.product()) this.fillForm(this.product()!);
  }

  private fillForm(p: Product) {
    this.form.reset({
      name: p.name,
      description: p.description,
      price: p.price,
      productTypeId: p.productTypeId,
      categoryIds: p.categories.map(c => c.id),
      format: p.format ?? '',
      vintedUrl: p.vintedUrl ?? '',
      isActive: p.isActive,
      isSoldOut: p.isSoldOut,
      hasDiscount: p.discountPercentage != null,
      discountPercentage: p.discountPercentage,
      discountStartsAt: toLocalInput(p.discountStartsAt),
      discountEndsAt: toLocalInput(p.discountEndsAt),
    });
  }

  private fields(): ProductFields {
    const { hasDiscount, discountPercentage, discountStartsAt, discountEndsAt, vintedUrl, ...rest } = this.form.getRawValue();
    return {
      ...rest,
      vintedUrl: vintedUrl.trim(),
      discountPercentage: hasDiscount ? discountPercentage : null,
      discountStartsAt: hasDiscount ? fromLocalInput(discountStartsAt) : null,
      discountEndsAt: hasDiscount ? fromLocalInput(discountEndsAt) : null,
    };
  }

  // =====================================================================
  // Catégories (plusieurs choix possibles)
  // =====================================================================

  hasCategory(id: number) {
    return this.form.controls.categoryIds.value.includes(id);
  }

  toggleCategory(id: number) {
    const control = this.form.controls.categoryIds;
    control.setValue(this.hasCategory(id) ? control.value.filter(v => v !== id) : [...control.value, id]);
    control.markAsTouched();
  }

  /** Vrai si le type choisi est "Coffret" (affiche un conseil de saisie). */
  isBundle() {
    return this.types().find(t => t.id === this.form.controls.productTypeId.value)?.slug === BUNDLE_SLUG;
  }

  // =====================================================================
  // Fichiers : contrôle commun (création et ajout en modification)
  // =====================================================================

  async onFilesSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const chosen = Array.from(input.files ?? []);
    input.value = ''; // permet de re-sélectionner le même fichier
    if (chosen.length === 0) return;

    const errors: string[] = [];
    const accepted: File[] = [];
    let count = this.imageCount();

    this.isProcessing.set(true);
    for (const original of chosen) {
      if (count >= MAX_IMAGES) {
        errors.push(`Maximum ${MAX_IMAGES} images : « ${original.name} » ignorée.`);
      } else if (!ALLOWED_TYPES.includes(original.type)) {
        errors.push(`« ${original.name} » : format non accepté (JPEG, PNG ou WebP).`);
      } else {
        // Réduction avant envoi : un cliché de téléphone de plusieurs Mo devient une image web légère
        const file = await optimizeImage(original);
        if (file.size > MAX_FILE_SIZE) {
          errors.push(`« ${original.name} » dépasse 5 Mo.`);
        } else {
          accepted.push(file);
          count++;
        }
      }
    }
    this.isProcessing.set(false);
    this.imageErrors.set(errors);
    if (accepted.length === 0) return;

    if (this.isEdit) {
      this.runImageAction(this.adminProductService.addImages(this.product()!.id, accepted), 'Images ajoutées.');
    } else {
      this.newImages.update(list => [...list, ...accepted.map(file => ({ file, previewUrl: URL.createObjectURL(file) }))]);
    }
  }

  // =====================================================================
  // Création : images locales
  // =====================================================================

  setMainNew(index: number) {
    this.mainImageIndex.set(index);
  }

  removeNew(index: number) {
    URL.revokeObjectURL(this.newImages()[index].previewUrl);
    this.newImages.update(list => list.filter((_, i) => i !== index));
    const main = this.mainImageIndex();
    if (index === main) this.mainImageIndex.set(0);
    else if (index < main) this.mainImageIndex.set(main - 1);
  }

  // =====================================================================
  // Modification : chaque action sur les images est enregistrée tout de suite par l'API
  // =====================================================================

  setMainExisting(image: ProductImage) {
    if (image.isMain) return;
    this.runImageAction(this.adminProductService.setMainImage(this.product()!.id, image.id), 'Image principale modifiée.');
  }

  deleteExisting(image: ProductImage) {
    if (!confirm('Supprimer définitivement cette image ?')) return;
    this.runImageAction(this.adminProductService.deleteImage(this.product()!.id, image.id), 'Image supprimée.');
  }

  moveExisting(index: number, direction: -1 | 1) {
    const ids = this.product()!.images.map(i => i.id);
    const target = index + direction;
    if (target < 0 || target >= ids.length) return;
    [ids[index], ids[target]] = [ids[target], ids[index]];
    this.runImageAction(this.adminProductService.reorderImages(this.product()!.id, ids));
  }

  private runImageAction(request: ReturnType<AdminProductService['setMainImage']>, success?: string) {
    this.imageBusy.set(true);
    this.serverErrors.set([]);
    request.subscribe({
      next: product => {
        this.product.set(product);
        this.changed = true;
        this.imageBusy.set(false);
        if (success) this.snackbar.success(success);
      },
      error: err => {
        this.serverErrors.set(Array.isArray(err) ? err : ['Action impossible sur cette image.']);
        this.imageBusy.set(false);
      },
    });
  }

  // =====================================================================
  // Enregistrement
  // =====================================================================

  submit() {
    if (this.form.invalid || this.imageCount() === 0) {
      this.form.markAllAsTouched();
      if (this.imageCount() === 0) this.imageErrors.set(['Ajoutez au moins une image.']);
      return;
    }

    this.isSubmitting.set(true);
    this.serverErrors.set([]);

    const request = this.isEdit
      ? this.adminProductService.updateProduct(this.product()!.id, this.fields())
      : this.adminProductService.createProduct({
          ...this.fields(),
          images: this.newImages().map(i => i.file),
          mainImageIndex: this.mainImageIndex(),
        });

    request.subscribe({
      next: product => {
        this.snackbar.success(this.isEdit ? `Produit « ${product.name} » enregistré.` : `Produit « ${product.name} » créé.`);
        this.dialogRef.close(product);
      },
      error: err => {
        this.isSubmitting.set(false);
        this.serverErrors.set(Array.isArray(err) ? err : ["Une erreur est survenue lors de l'enregistrement."]);
      },
    });
  }

  cancel() {
    this.dialogRef.close(this.changed ? this.product()! : undefined);
  }

  hasError(control: keyof typeof this.form.controls) {
    const c = this.form.controls[control];
    return c.invalid && c.touched;
  }
}
