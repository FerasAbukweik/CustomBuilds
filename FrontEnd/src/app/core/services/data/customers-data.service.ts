import { defer, finalize, of, tap } from 'rxjs';
import { Injectable, inject, signal } from '@angular/core';

import { OrdersService } from './orders.service';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import type { CustomerDTO } from '../../dtos/customers/customer.dto';

@Injectable()
export class CustomersDataService {
  private readonly service = inject(OrdersService);
  readonly orders = signal<AdminOrderDTO[]>([]);
  readonly loadingHistory = signal(false);
  readonly records = signal<CustomerDTO[]>([]);

  readonly hasMore = signal(true);
  readonly loading = signal(false);
  readonly hasMoreHistory = signal(true);

  load(isAdmin: boolean, append = false) {
    return defer(() => {
      if (!isAdmin || (append && (this.loading() || !this.hasMore()))) return of(undefined);
      if (!append) this.records.set([]);

      const taken = this.records().length;
      this.loading.set(true);
      return this.service.customers({ taken, sectionSize: 20 }).pipe(
        tap(({ data, totalCount }) => {
          this.records.update((rows) => [...rows, ...data]);
          this.hasMore.set(data.length > 0 && this.records().length < totalCount);
        }),
        finalize(() => this.loading.set(false)),
      );
    });
  }

  loadHistory(id?: string, append = false) {
    return defer(() => {
      if (!append) {
        this.orders.set([]);
        this.hasMoreHistory.set(true);
      }
      if (!id || (append && (this.loadingHistory() || !this.hasMoreHistory()))) return of(undefined);

      const taken = this.orders().length;
      this.loadingHistory.set(true);
      return this.service.customerOrders(id, { taken, sectionSize: 20 }).pipe(
        tap(({ data, totalCount }) => {
          this.orders.update((rows) => [...rows, ...data]);
          this.hasMoreHistory.set(data.length > 0 && this.orders().length < totalCount);
        }),
        finalize(() => this.loadingHistory.set(false)),
      );
    });
  }
}
