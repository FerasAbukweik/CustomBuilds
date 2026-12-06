import { Component, ElementRef, afterRenderEffect, inject, viewChild } from '@angular/core';
import { NotificationService } from '../../../core/services/local/notification.service';

@Component({
  selector: 'cb-notification',
  templateUrl: './notification.html',
  styleUrl: './notification.css',
})
export class Notification {
  private readonly region = viewChild.required<ElementRef<HTMLElement>>('region');

  constructor() {
    afterRenderEffect(() => {
      const element = this.region().nativeElement;
      if (this.notification.message()) element.showPopover?.();
      else element.hidePopover?.();
    });
  }

  protected readonly notification = inject(NotificationService);
}
