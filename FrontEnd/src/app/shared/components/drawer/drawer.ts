import { Component, input, output, viewChild } from '@angular/core';
import { Dialog } from '../dialog/dialog';

@Component({
  selector: 'cb-drawer',
  imports: [Dialog],
  template: `
    <cb-dialog placement="end" [padded]="false" [label]="title()" (closed)="closed.emit()">
      <header
        class="sticky top-0 z-10 flex items-start justify-between gap-4 border-b border-graphite/10 bg-canvas-light px-5 py-4 sm:px-7"
      >
        <div class="min-w-0">
          <h2 class="text-2xl font-bold wrap-anywhere">{{ title() }}</h2>
          @if (subtitle(); as text) {
            <p class="mt-1 text-sm text-muted">{{ text }}</p>
          }
        </div>
        <button type="button" class="action-pill shrink-0 text-sm" autofocus (click)="close()">
          Close
        </button>
      </header>
      <ng-content />
    </cb-dialog>
  `,
})
export class Drawer {
  readonly title = input.required<string>();
  readonly subtitle = input('');
  readonly closed = output<void>();
  private readonly dialog = viewChild.required(Dialog);

  close(): void {
    this.dialog().close();
  }
}
