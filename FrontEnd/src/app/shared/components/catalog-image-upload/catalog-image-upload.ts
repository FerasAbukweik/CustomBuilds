import { Component, effect, input, model, signal } from '@angular/core';

@Component({
  selector: 'cb-catalog-image-upload',
  templateUrl: './catalog-image-upload.html',
})
export class CatalogImageUpload {
  readonly label = input.required<string>();
  readonly image = input('');
  readonly disabled = input(false);
  readonly file = model<File | null | undefined>(undefined);
  protected readonly preview = signal('');
  protected readonly error = signal('');

  constructor() {
    effect((onCleanup) => {
      const file = this.file();
      if (file) {
        const url = URL.createObjectURL(file);
        this.preview.set(url);
        onCleanup(() => URL.revokeObjectURL(url));
        return;
      }

      this.preview.set(file === null ? '' : this.image());
    });
  }

  protected remove(): void {
    this.error.set('');
    this.file.set(null);
  }

  protected choose(input: HTMLInputElement): void {
    const file = input.files?.[0];
    if (!file || this.disabled()) return;

    input.value = '';
    if (!file.size || file.size > 5 * 1024 * 1024
      || !['image/webp', 'image/jpeg', 'image/png'].includes(file.type)) {
      this.error.set('Choose a non-empty WebP, JPEG or PNG image of up to 5 MB.');
      return;
    }

    this.error.set('');
    this.file.set(file);
  }
}
