import { PageReadCache } from '../local/page-read-cache';
import type { NotificationDTO } from '../../dtos/orders/notification.dto';
import { defer, finalize, firstValueFrom, of, tap } from 'rxjs';
import { rollbackOnFailure } from '../../utils/rollback-on-failure';
import { NotificationsApiService } from '../api/notifications-api.service';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import type { OrderNotification } from '../../models/order-notification';
import { orderStatusText } from '../../utils/order-tracking.data';
import { AuthService } from './auth.service';

@Injectable({ providedIn: 'root' })
export class OrderNotificationsService {
  private readonly cache = inject(PageReadCache);
  private readonly api = inject(NotificationsApiService);
  private offset = 0;
  private generation?: symbol;
  readonly loading = signal(false);
  readonly hasMore = signal(true);
  private readonly auth = inject(AuthService);
  private readonly accountId = computed(() => this.auth.account()?.id);
  private readonly messages = signal<OrderNotification[]>([]);
  readonly items = this.messages.asReadonly();

  constructor() {
    effect((onCleanup) => {
      const id = this.accountId();
      this.messages.set([]);
      this.offset = 0;
      this.hasMore.set(true);
      if (!id) return;

      let stopped = false;
      let connectedBefore = false;
      let hub: HubConnection | undefined;
      let retry: ReturnType<typeof setTimeout>;
      const connect = async () => {
        try {
          if (!hub) {
            const { HubConnectionBuilder } = await import('@microsoft/signalr');
            if (stopped) return;
            hub = new HubConnectionBuilder().withUrl('/hubs/notifications').build();
            hub.on('NewNotification', (notification: NotificationDTO) => {
              if (this.accountId() !== id) return;

              this.cache.invalidate('orders', 'notifications');
              const message = this.toMessage(notification);
              this.messages.update((items) => [message, ...items.filter((item) => item.id !== message.id)]);
              this.prepareList();
            });
            hub.onclose(() => {
              if (!stopped) retry = setTimeout(connect, 5000);
            });
          }
          await hub.start();
          if (!stopped && connectedBefore) {
            this.cache.invalidate('orders', 'notifications');
            this.prepareList();
          }
          connectedBefore = true;
        } catch (error) {
          if (stopped) return;
          if (error instanceof Error && 'statusCode' in error && error.statusCode === 401) {
            await firstValueFrom(this.auth.refresh()).catch(() => false);
          }
          if (!stopped) retry = setTimeout(connect, 5000);
        }
      };

      void connect();
      onCleanup(() => {
        stopped = true;
        clearTimeout(retry);
        void hub?.stop();
      });
    });
  }

  prepareList(): void {
    const generation = this.cache.generation('notifications');
    if (generation !== this.generation) {
      this.generation = generation;
      this.offset = 0;
      this.hasMore.set(true);
    }
  }

  loadMore() {
    return defer(() => {
      const account = this.accountId();
      if (!account || this.loading() || !this.hasMore()) return of(undefined);

      const taken = this.offset;
      this.loading.set(true);
      return this.api.list({ taken, sectionSize: 10 }).pipe(
        tap(({ data, totalCount }) => {
          if (this.accountId() !== account) return;

          if (taken !== this.offset) return;
          this.offset = taken + data.length;
          this.hasMore.set(data.length > 0 && this.offset < totalCount);
          this.messages.update((items) => {
            if (!taken) return data.map((row) => this.toMessage(row));
            const known = new Set(items.map(({ id }) => id));
            return [...items, ...data.filter(({ id }) => !known.has(id)).map((row) => this.toMessage(row))];
          });
        }),
        finalize(() => this.loading.set(false)),
      );
    });
  }

  markAllRead() {
    return defer(() => {
      const account = this.accountId();
      if (!account) return of(undefined);

      const affected = new Set(this.messages().filter(({ unread }) => unread).map(({ id }) => id));
      if (!affected.size && !this.hasMore()) return of(undefined);
      this.setUnread(affected, false);

      return this.api.markAllRead().pipe(
        tap(() => {
          if (this.accountId() === account) this.generation = this.cache.generation('notifications');
        }),
        rollbackOnFailure(() => {
          if (this.accountId() === account) this.setUnread(affected, true);
        }),
      );
    });
  }

  private setUnread(ids: Set<string>, unread: boolean): void {
    this.messages.update((items) => items.map((item) => ids.has(item.id) ? { ...item, unread } : item));
  }

  private toMessage(notification: NotificationDTO): OrderNotification {
    const { id, orderId, status, createdAt, isRead } = notification;
    const text = orderStatusText[status];

    return { id, orderId, title: text.label, description: text.details, time: new Date(createdAt), unread: !isRead };
  }
}
