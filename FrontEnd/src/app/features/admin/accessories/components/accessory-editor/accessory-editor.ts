import { controllerLabels, ControllerType } from '../../../../../core/models/controller-type';
import { Component, input, model, output } from '@angular/core';
import { AccessoryDTO } from '../../../../../core/dtos/accessories/accessory.dto';
import { createAccessoryForm } from './accessory-form';
import { CatalogImageUpload } from '../../../../../shared/components/catalog-image-upload/catalog-image-upload';
import { Drawer } from '../../../../../shared/components/drawer/drawer';
import { ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'cb-accessory-editor',
  imports: [ReactiveFormsModule, Drawer, CatalogImageUpload],
  templateUrl: './accessory-editor.html',
})
export class AccessoryEditor {
  protected readonly controllerLabels = controllerLabels;
  protected readonly controllerTypes = [ControllerType.PS5, ControllerType.Xbox];
  readonly product = input.required<AccessoryDTO | 'new'>();
  readonly fields = input.required<ReturnType<typeof createAccessoryForm>>();
  readonly error = input.required<string>();
  readonly saving = input.required<boolean>();
  readonly imageFile = model<File | null | undefined>(undefined);
  readonly closed = output<void>();
  readonly submitted = output<void>();
}
