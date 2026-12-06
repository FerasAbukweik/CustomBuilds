import { OrderStatus } from '../../models/order-status';
import { tap } from 'rxjs';
import { Injectable, inject, signal } from '@angular/core';
import { ControllerPartsService } from './controller-parts.service';
import { OrdersService } from './orders.service';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import type { OrderOverviewDTO } from '../../dtos/orders/order-overview.dto';

@Injectable()
export class OverviewDataService {
  private readonly service = inject(OrdersService);
  private readonly parts = inject(ControllerPartsService);
  readonly overview = signal<OrderOverviewDTO>({ queued: 0, metrics: [] });
  readonly recent = signal<AdminOrderDTO[]>([]);

  readonly lowStock = signal<{ name: string; stock: number }[]>([]);
  readonly lowStockCount = signal(0);

  loadOverview() {
    const to = new Date();
    to.setHours(0, 0, 0, 0);
    to.setDate(to.getDate() + 1);
    const from = new Date(to);
    from.setDate(from.getDate() - 14);

    return this.service.overview(from, to).pipe(tap((overview) => this.overview.set(overview)));
  }

  loadStock() {
    return this.parts.lowStock().pipe(
      tap(({ data, totalCount }) => {
        this.lowStock.set(data);
        this.lowStockCount.set(totalCount);
      }),
    );
  }

  loadRecent(status?: OrderStatus) {
    return this.service
      .recentOrders(status)
      .pipe(tap((rows) => this.recent.set(rows)));
  }
}
