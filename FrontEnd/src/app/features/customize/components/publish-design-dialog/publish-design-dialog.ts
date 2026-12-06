import { Component, input, output, inject, signal } from '@angular/core';
import { Dialog } from '../../../../shared/components/dialog/dialog';
import { ControllerBuilderService } from '../../../../core/services/data/controller-builder.service';
import { DesignCatalogService } from '../../../../core/services/data/design-catalog.service';
import { NotificationService } from '../../../../core/services/local/notification.service';
import { finalize } from 'rxjs';

@Component({
  selector: 'cb-publish-design-dialog',
  imports: [Dialog],
  templateUrl: './publish-design-dialog.html',
})
export class PublishDesignDialog {
  readonly selection = input.required<number[]>();
  readonly closed = output<void>();
  private readonly builder = inject(ControllerBuilderService);
  private readonly catalog = inject(DesignCatalogService);
  private readonly notifications = inject(NotificationService);

  protected readonly publishing = signal(false);
  protected readonly publishError = signal('');

  protected publish(event: Event, name: string, description: string): void {
    event.preventDefault();
    if (this.publishing() || !name.trim() || !description.trim()) return;

    this.publishing.set(true);
    this.publishError.set('');

    const data = this.builder.data();
    const selection = this.selection();
    const options = this.builder.designOptions(selection);
    if (!options) {
      this.publishing.set(false);
      this.publishError.set('Reload the controller options and try again.');
      return;
    }

    this.catalog.publish({
      platform: data.id,
      name: name.trim(),
      description: description.trim(),
    }, options)
      .pipe(finalize(() => this.publishing.set(false)))
      .subscribe({
        next: () => {
          this.closed.emit();
          this.notifications.show('Added to Designs');
        },
        error: (error) =>
          this.publishError.set(
            this.notifications.showError(error, 'Could not add the design. Try again.'),
          ),
      });
  }
}
