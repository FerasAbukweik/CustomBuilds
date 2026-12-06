import { tap } from 'rxjs';
import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import type { ShippingAddressDTO } from '../../dtos/orders/shipping-address.dto';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { OrderDTO } from '../../dtos/orders/order.dto';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import type { CustomerDTO } from '../../dtos/customers/customer.dto';
import type { FulfillmentDTO } from '../../dtos/orders/fulfillment.dto';
import type { LazyResponseDTO } from '../../dtos/pagination/lazy-response.dto';
import type { OrderOverviewDTO } from '../../dtos/orders/order-overview.dto';
import type { AdminOrderFiltersDTO } from '../../dtos/orders/admin-order-filters.dto';
import type { OrderStageTotalDTO } from '../../dtos/orders/order-stage-total.dto';

function orderParams(filters: AdminOrderFiltersDTO): Record<string, string | number> {
  return Object.fromEntries(Object.entries(filters).filter(([, value]) => value !== undefined));
}

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('orders');
  private readonly readAddresses = injectCachedGet('addresses');
  private readonly url = '/api/orders';

  list(page: LazyRequestDTO, search = '') {
    return this.read<LazyResponseDTO<OrderDTO>>(this.url, {
      params: { ...page, ...(search ? { search } : {}) },
    });
  }

  get(id: string) {
    return this.read<OrderDTO>(this.url + '/' + encodeURIComponent(id));
  }

  listAdminPage(
    page: LazyRequestDTO,
    filters: AdminOrderFiltersDTO) {
    return this.read<LazyResponseDTO<AdminOrderDTO>>(this.url + '/admin', {
      params: { ...page, ...orderParams(filters) },
    });
  }

  stageTotals() {
    return this.read<OrderStageTotalDTO[]>(this.url + '/admin/stage-totals');
  }

  overview(
    from: Date,
    to: Date) {
    return this.read<OrderOverviewDTO>(this.url + '/admin/overview', {
      params: { from: from.toISOString(), to: to.toISOString() },
    });
  }

  customers(page: LazyRequestDTO) {
    return this.read<LazyResponseDTO<CustomerDTO>>(this.url + '/customers', { params: { ...page } });
  }

  shippingAddresses(page: LazyRequestDTO) {
    return this.readAddresses<LazyResponseDTO<ShippingAddressDTO>>(this.url + '/shipping-addresses', { params: { ...page } });
  }

  disableAddress(id: string) {
    return this.http.patch<void>(this.url + '/shipping-addresses/' + encodeURIComponent(id) + '/disable', null).pipe(
      tap(() => this.cache.invalidate('addresses')),
    );
  }

  place(
    address: string,
    express: boolean) {
    return this.http.post<OrderDTO>(this.url + '/checkout', { address, express }).pipe(
      tap(() => this.cache.invalidate('cart', 'orders', 'addresses', 'parts', 'accessories', 'designs', 'notifications')),
    );
  }

  advance(
    order: AdminOrderDTO,
    fulfillment: FulfillmentDTO) {
    return this.http.patch<string>(
      this.url + '/' + encodeURIComponent(order.id) + '/fulfillment',
      { ...fulfillment, version: order.version },
    ).pipe(
      tap(() => this.cache.invalidate('orders', 'notifications')),
    );
  }
}
