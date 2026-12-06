import { OrderStatus } from '../../models/order-status';
import { rollbackOnFailure } from '../../utils/rollback-on-failure';
import { appendPage } from '../../utils/append-page';
import { catchError, defer, EMPTY, finalize, map, of, tap, throwError } from 'rxjs';
import type { AdminOrderFiltersDTO } from '../../dtos/orders/admin-order-filters.dto';

import { Injectable, inject, signal } from '@angular/core';
import { OrdersService } from './orders.service';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import type { FulfillmentDTO } from '../../dtos/orders/fulfillment.dto';
import type { OrderStageTotalDTO } from '../../dtos/orders/order-stage-total.dto';
import { orderStatuses } from '../../utils/order-tracking.data';

@Injectable()
export class FulfillmentDataService {
  private readonly fulfillment = inject(OrdersService);
  readonly orders = signal<AdminOrderDTO[]>([]);
  readonly openedOrder = signal<AdminOrderDTO | undefined>(undefined);
  readonly totals = signal<OrderStageTotalDTO[]>([]);
  private request = 0;
  readonly remaining = signal(0);
  readonly loadingPage = signal(false);
  readonly loaded = signal(false);

  reset() {
    this.request++;
    this.orders.set([]);
    this.remaining.set(0);
    this.loadingPage.set(false);
    this.loaded.set(false);
  }

  loadMore(filters: AdminOrderFiltersDTO) {
    return defer(() => {
      if (this.loadingPage() || (this.loaded() && this.remaining() === 0)) return of(undefined);

      return this.loadPage(filters);
    });
  }

  private loadPage(filters: AdminOrderFiltersDTO) {
    return defer(() => {
      const taken = this.orders().length;
      const request = ++this.request;
      this.loadingPage.set(true);

      return this.fulfillment.adminOrdersPage({ taken, sectionSize: 20 }, filters).pipe(
        tap(({ data, totalCount }) => {
          if (request !== this.request) return;

          this.loaded.set(true);
          this.orders.update((orders) => appendPage(orders, data));
          this.remaining.set(
            this.orders().length > taken ? Math.max(0, totalCount - this.orders().length) : 0,
          );
        }),
        catchError((error: unknown) =>
          request === this.request ? throwError(() => error) : EMPTY,
        ),
        finalize(() => {
          if (request === this.request) this.loadingPage.set(false);
        }),
      );
    });
  }

  loadTotals() {
    return this.fulfillment.stageTotals().pipe(tap((rows) => this.totals.set(rows)));
  }

  advance(current: AdminOrderDTO, change: FulfillmentDTO, stageFilter: () => OrderStatus | null) {
    return defer(() => {
      const stage = change.stage;
      const draft = { ...current, ...change };
      this.openedOrder.set(draft);
      this.orders.update((orders) => orders.map((row) => (row.id === current.id ? draft : row)));

      const previousTotals = this.totals();
      this.totals.update((totals) =>
        orderStatuses.map((status) => {
          const total = totals.find((row) => row.stage === status);
          const delta = Number(status === stage) - Number(status === current.stage);
          return {
            stage: status,
            count: (total?.count ?? 0) + delta,
            total: (total?.total ?? 0) + delta * current.total,
          };
        }),
      );

      return this.fulfillment.advance(current, change).pipe(
        map((updated) => {
          if (this.openedOrder()?.id === current.id) this.openedOrder.set(updated);
          const visible = stageFilter() === null || stageFilter() === stage;
          this.orders.update((orders) =>
            orders.flatMap((row) => (row.id !== current.id ? [row] : visible ? [updated] : [])),
          );
        }),
        rollbackOnFailure(() => {
          this.totals.set(previousTotals);
          if (this.openedOrder() === draft) this.openedOrder.set(current);
          this.orders.update((orders) => orders.map((row) => (row === draft ? current : row)));
        }),
      );
    });
  }
}
