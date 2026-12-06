import { Component, input, output, model } from '@angular/core';
import { Drawer } from '../../../../../shared/components/drawer/drawer';
import { CatalogImageUpload } from '../../../../../shared/components/catalog-image-upload/catalog-image-upload';
import { createPartOptionForm } from './part-option-form';
import { ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'cb-part-option-editor',
  imports: [ReactiveFormsModule, Drawer, CatalogImageUpload],
  templateUrl: './part-option-editor.html',
})
export class PartOptionEditor {
  readonly adding = input.required<boolean>();
  readonly subtitle = input.required<string>();
  readonly fields = input.required<ReturnType<typeof createPartOptionForm>>();
  readonly saving = input.required<boolean>();
  readonly error = input.required<string>();
  readonly imageFile = model<File | null | undefined>(undefined);
  readonly submitted = output<void>();
  readonly closed = output<void>();
}
