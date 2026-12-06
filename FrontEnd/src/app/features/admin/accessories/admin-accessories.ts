import { AccessoryEditor } from './components/accessory-editor/accessory-editor';
import { createAccessoryForm } from './components/accessory-editor/accessory-form';
import { injectViewRequest } from '../../../core/utils/view-request';
import { timer, finalize } from 'rxjs';
import { AdminAccessoriesDataService } from '../../../core/services/data/admin-accessories-data.service';
import { CurrencyPipe } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { AccessoryDTO } from '../../../core/dtos/accessories/accessory.dto';
import { controllerLabels } from '../../../core/models/controller-type';
import { NotificationService } from '../../../core/services/local/notification.service';

import { Visable } from '../../../shared/directives/visable/visable';

@Component({
  providers: [AdminAccessoriesDataService],
  selector: 'cb-admin-accessories',
  imports: [AccessoryEditor, CurrencyPipe, RouterLink, Visable],
  templateUrl: './admin-accessories.html',
})
export class AdminAccessories {
  private readonly observe = injectViewRequest();
  protected readonly catalog = inject(AdminAccessoriesDataService);
  private readonly notifications = inject(NotificationService);

  protected readonly query = signal('');
  protected readonly applyingSearch = signal(true);
  protected readonly editor = signal<AccessoryDTO | 'new' | null>(null);
  protected readonly saveError = signal('');
  protected readonly toggleError = signal('');
  protected readonly products = this.catalog.products;
  protected readonly loading = this.catalog.loading;
  protected readonly loadError = signal('');
  protected readonly remaining = this.catalog.remaining;
  protected readonly controllerLabels = controllerLabels;
  protected readonly loaded = this.catalog.loaded;
  protected readonly form = createAccessoryForm(inject(FormBuilder));

  protected openEditor(product?: AccessoryDTO): void {
    this.imageFile.set(undefined);
    this.form.reset({
      platform: product?.platform ?? '',
      name: product?.name ?? '',
      category: product?.category ?? '',
      price: product?.price ?? 0,
      image: product?.image ?? '',
      description: product?.description ?? '',
    });
    this.saveError.set('');
    this.editor.set(product ?? 'new');
  }

  protected readonly saving = signal(false);
  protected readonly imageFile = signal<File | null | undefined>(undefined);
  protected readonly pendingToggle = signal<string | null>(null);

  constructor() {
    effect((onCleanup) => {
      const search = this.query().trim();
      this.applyingSearch.set(true);
      const sub = timer(search ? 180 : 0).subscribe(() => {
        this.loadError.set('');
        this.catalog.reset(search);
        this.applyingSearch.set(false);
      });
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected loadMore() {
    this.observe(this.catalog.loadMore(), 'Could not load accessories.', this.loadError);
  }

  protected save(): void {
    const editing = this.editor();
    if (
      !editing ||
      this.saving() ||
      this.loading() ||
      this.pendingToggle()
    )
      return;

    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    const { platform, name, category, price, image, description } = this.form.getRawValue();
    if (!platform) return;

    const product = {
      platform,
      name: name.trim(),
      category: category.trim(),
      price,
      image: image.trim(),
      description: description.trim(),
    };
    this.saving.set(true);

    this.editor.set(null);

    this.catalog
      .save(editing, product, this.imageFile())
      .pipe(
        finalize(() => {
          this.saving.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.editor.set(null);
          this.notifications.show(editing === 'new' ? 'Accessory added' : 'Accessory updated');
        },
        error: (error) => {
          this.editor.set(editing);
          this.saveError.set(
            this.notifications.showError(error, 'The accessory could not be saved.'),
          );
          return;
        },
      });
  }

  protected toggle(product: AccessoryDTO): void {
    if (this.pendingToggle() || this.saving() || this.loading()) return;

    this.toggleError.set('');
    const enabled = !product.enabled;
    this.pendingToggle.set(product.id);
    this.catalog
      .toggle(product)
      .pipe(
        finalize(() => {
          this.pendingToggle.set(null);
        }),
      )
      .subscribe({
        next: () => {
          this.notifications.show(enabled ? 'Accessory enabled' : 'Accessory disabled');
        },
        error: (error) => {
          this.toggleError.set(
            this.notifications.showError(error, 'Availability could not be saved.'),
          );
          return;
        },
      });
  }
}
