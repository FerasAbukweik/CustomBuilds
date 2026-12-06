import { LoadingIndicator } from '../../../shared/components/loading-indicator/loading-indicator';
import { ControllerPreview } from '../../../shared/components/controller-preview/controller-preview';
import { Visable } from '../../../shared/directives/visable/visable';
import { DesignEditor } from './components/design-editor/design-editor';
import { finalize } from 'rxjs';
import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import type { ControllerDesignDTO } from '../../../core/dtos/controllers/controller-design.dto';
import { controllersByType } from '../../../core/data/controller-platforms';
import { ControllerType } from '../../../core/models/controller-type';
import { DesignCatalogService } from '../../../core/services/data/design-catalog.service';
import { apiError } from '../../../core/utils/api-error';
import { NotificationService } from '../../../core/services/local/notification.service';

@Component({
  selector: 'cb-admin-designs',
  imports: [LoadingIndicator, ControllerPreview, DesignEditor, Visable],
  templateUrl: './admin-designs.html',
})
export class AdminDesigns {
  protected readonly catalog = inject(DesignCatalogService);
  private readonly notifications = inject(NotificationService);
  private readonly designs = this.catalog.adminDesigns;
  protected readonly platforms = Object.values(controllersByType);
  protected readonly platform = signal(ControllerType.PS5);
  protected readonly visible = computed(() =>
    this.designs().filter((design) => design.preview.platform === this.platform()),
  );
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly editError = signal('');
  protected draft: ControllerDesignDTO | null = null;

  constructor() {
    effect((onCleanup) => {
      const platform = this.platform();
      const request = untracked(() => this.load(platform));
      onCleanup(() => request?.unsubscribe());
    });
  }

  protected load(platform = this.platform(), append = false) {
    if (append && this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    return this.catalog
      .listAdmin(controllersByType[platform].id, append)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        error: (error) => this.error.set(apiError(error, 'Could not load designs.')),
      });
  }

  protected edit(design: ControllerDesignDTO): void {
    this.draft = { ...design };
    this.editError.set('');
  }

  protected save(): void {
    if (!this.draft || this.saving()) return;

    this.saving.set(true);
    this.editError.set('');

    const draft = this.draft;
    this.draft = null;
    this.catalog
      .save(draft)
      .pipe(
        finalize(() => {
          this.saving.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.draft = null;
          this.notifications.show('Design saved');
        },
        error: (error) => {
          this.draft = draft;
          this.editError.set(
            this.notifications.showError(error, 'Could not save. Refresh the page and try again.'),
          );
        },
      });
  }
}
