import { LoadingIndicator } from '../../../loading-indicator/loading-indicator';
import { Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';

import { injectViewRequest } from '../../../../../core/utils/view-request';
import { Visable } from '../../../../directives/visable/visable';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { OrderNotificationsService } from '../../../../../core/services/data/order-notifications.service';

@Component({
  imports: [LoadingIndicator, DatePipe, RouterLink, Visable],
  selector: 'cb-header-notifications',
  templateUrl: './header-notifications.html',
  styleUrl: './header-notifications.css',
  host: {
    '(document:pointerdown)': 'closeOutside($event)',
    '(document:keydown.escape)': 'closeWithKeyboard()',
  },
})
export class HeaderNotifications {
  readonly signedIn = input.required<boolean>();
  readonly loginRequested = output<void>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  protected readonly open = signal(false);
  protected readonly notifications = inject(OrderNotificationsService);
  protected readonly items = this.notifications.items;

  private readonly observe = injectViewRequest();
  protected readonly error = signal('');

  protected loadMore(): void {
    this.observe(this.notifications.loadMore(), 'Could not load notifications.', this.error);
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
    } else {
      if (this.signedIn()) this.notifications.prepareList();
      this.open.set(true);
    }
  }

  protected closeOutside(event: PointerEvent): void {
    if (this.open() && !event.composedPath().includes(this.host.nativeElement)) {
      this.close();
    }
  }

  protected closeWithKeyboard(): void {
    if (this.open()) this.closeAndRestoreFocus();
  }

  protected requestLogin(): void {
    this.closeAndRestoreFocus();
    this.loginRequested.emit();
  }

  private closeAndRestoreFocus(): void {
    this.close();
    this.trigger().nativeElement.focus();
  }

  private close(): void {
    this.open.set(false);
    if (this.signedIn()) {
      this.observe(this.notifications.markAllRead(), 'Could not mark notifications as read.');
    }
  }
}
