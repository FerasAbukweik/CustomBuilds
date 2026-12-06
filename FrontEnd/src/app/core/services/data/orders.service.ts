import { PageReadCache } from '../local/page-read-cache';
import { OrderStatus } from '../../models/order-status';
import { rollbackOnFailure } from '../../utils/rollback-on-failure';
import { catchError, defer, EMPTY, expand, finalize, map, of, reduce, switchMap, tap, throwError } from 'rxjs';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import type { AdminOrderFiltersDTO } from '../../dtos/orders/admin-order-filters.dto';
import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { OrderDTO } from '../../dtos/orders/order.dto';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import type { FulfillmentDTO } from '../../dtos/orders/fulfillment.dto';
import { controllerPlatforms } from '../../data/controller-platforms';

import { OrdersApiService } from '../api/orders-api.service';
import { AuthService } from './auth.service';

function withControllerImages<T extends OrderDTO>(order: T): T {
  return {
    ...order,
    items: order.items.map((item) =>
      item.controllerType && !item.image
        ? {
            ...item,
            image: controllerPlatforms[item.controllerType].imagePreview.thumbnail,
          }
        : item,
    ),
  };
}

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly cache = inject(PageReadCache);
  private readonly api = inject(OrdersApiService);
  private readonly auth = inject(AuthService);
  private readonly shopperOrders = signal<OrderDTO[]>([]);
  private readonly detail = signal<OrderDTO | undefined>(undefined);
  readonly orders = this.shopperOrders.asReadonly();
  readonly remainingOrders = signal<number | null>(null);
  readonly loadingOrders = signal(false);
  private request = 0;
  private search = '';
  private listGeneration?: symbol;
  private detailGeneration?: symbol;

  constructor() {
    const accountId = computed(() => this.auth.account()?.id);
    effect(() => {
      accountId();
      this.request++;
      this.remainingOrders.set(null);
      this.loadingOrders.set(false);
      this.shopperOrders.set([]);
      this.detail.set(undefined);
    });
  }

  setSearch(search: string): void {
    if (this.search === search) return;

    this.search = search;
    this.request++;
    this.shopperOrders.set([]);
    this.remainingOrders.set(null);
    this.loadingOrders.set(false);
  }

  loadMoreOrders(append = true) {
    return defer(() => {
      const account = this.auth.account();
      if (!account || this.loadingOrders()) return of(undefined);
      const generation = this.cache.generation('orders');
      if (this.listGeneration !== generation) {
        this.shopperOrders.set([]);
        this.remainingOrders.set(null);
        this.listGeneration = generation;
      } else if (!append && this.remainingOrders() !== null) {
        return of(undefined);
      }

      return this.remainingOrders() !== 0
        ? this.loadOrders(account.id)
        : of(undefined);
    });
  }

  refreshOrder(id: string) {
    return defer(() => this.auth.ready()).pipe(
      switchMap(() => {
        const account = this.auth.account();
        if (!account) return of(undefined);
        const generation = this.cache.generation('orders');
        const detail = this.detail();
        if (this.detailGeneration === generation && detail?.id === id) return of(detail);

        const listed = this.listGeneration === generation && this.shopperOrders().find((item) => item.id === id);
        if (listed) return of(listed);

        return this.api.get(id).pipe(
          map(withControllerImages),
          catchError((error) =>
            error instanceof HttpErrorResponse && error.status === 404
              ? of(undefined)
              : throwError(() => error),
          ),
          tap((order) => {
            if (this.auth.account()?.id !== account.id) return;
            this.detail.set(order);
            this.detailGeneration = generation;
            this.shopperOrders.update((rows) =>
              rows.flatMap((row) => (row.id !== id ? [row] : order ? [order] : [])),
            );
          }),
        );
      }),
    );
  }

  findOrder(id?: string | null) {
    return (
      this.shopperOrders().find((row) => row.id === id) ??
      (this.detail()?.id === id ? this.detail() : undefined)
    );
  }

  adminOrdersPage(request: LazyRequestDTO, filters: AdminOrderFiltersDTO) {
    return this.api
      .listAdminPage(request, filters)
      .pipe(map((page) => ({ ...page, data: page.data.map(withControllerImages) })));
  }

  exportAdminOrders(filters: AdminOrderFiltersDTO) {
    const fetch = (taken: number) => this.api.listAdminPage({ taken, sectionSize: 100 }, filters);
    return fetch(0).pipe(
      map((page) => ({ ...page, taken: page.data.length })),
      expand((page) => page.data.length && page.taken < page.totalCount
        ? fetch(page.taken).pipe(map((next) => ({ ...next, taken: page.taken + next.data.length })))
        : EMPTY),
      reduce((rows, page) => rows.concat(page.data), [] as AdminOrderDTO[]),
    );
  }

  customers(page: LazyRequestDTO) {
    return this.api.customers(page);
  }

  shippingAddresses(page: LazyRequestDTO) {
    return this.api.shippingAddresses(page);
  }

  disableAddress(id: string) {
    return this.api.disableAddress(id);
  }

  overview(from: Date, to: Date) {
    return this.api.overview(from, to);
  }

  stageTotals() {
    return this.api.stageTotals();
  }

  customerOrders(id: string, page: LazyRequestDTO) {
    return this.adminOrdersPage(page, { accountId: id });
  }

  recentOrders(status?: OrderStatus) {
    return this.adminOrdersPage({ taken: 0, sectionSize: 12 }, { status }).pipe(
      map((page) => page.data),
    );
  }

  place(address: string, express: boolean) {
    return defer(() => {
      const accountId = this.auth.account()?.id;
      return this.api.place(address, express).pipe(
        map(withControllerImages),
        tap((order) => {
          if (this.auth.account()?.id !== accountId) return;
          this.detail.set(order);
          this.detailGeneration = this.cache.generation('orders');
          if (!this.search)
            this.shopperOrders.update((rows) => [
              order,
              ...rows.filter((row) => row.id !== order.id),
            ]);
        }),
      );
    });
  }

  advance(order: AdminOrderDTO, fulfillment: FulfillmentDTO) {
    return defer(() => {
      const previous = this.shopperOrders().find((row) => row.id === order.id);
      const detail = this.detail();
      const draft = { ...order, ...fulfillment };

      const replace = (from: OrderDTO, to: OrderDTO) => {
        this.shopperOrders.update((rows) => rows.map((row) => (row === from ? to : row)));
      };

      if (previous) replace(previous, draft);
      if (detail?.id === order.id) this.detail.set(draft);

      return this.api.advance(order, fulfillment).pipe(
        map((version) => {
          const saved = { ...draft, version };
          replace(draft, saved);
          if (this.detail() === draft) this.detail.set(saved);
          return saved;
        }),
        rollbackOnFailure(() => {
          if (previous) replace(draft, previous);
          if (this.detail() === draft) this.detail.set(detail);
        }),
      );
    });
  }

  private loadOrders(accountId: string) {
    return defer(() => {
      const taken = this.shopperOrders().length;
      const request = ++this.request;
      this.loadingOrders.set(true);

      return this.api.list({ taken, sectionSize: 20 }, this.search).pipe(
        tap(({ data, totalCount }) => {
          if (request !== this.request || this.auth.account()?.id !== accountId) return;

          this.shopperOrders.update((current) => [
            ...(taken === 0
              ? []
              : current.filter(({ id }) => !data.some((order) => order.id === id))),
            ...data.map(withControllerImages),
          ]);
          const loaded = this.shopperOrders().length;
          this.remainingOrders.set(loaded > taken ? Math.max(0, totalCount - loaded) : 0);
        }),
        finalize(() => {
          if (request === this.request) this.loadingOrders.set(false);
        }),
      );
    });
  }
}
