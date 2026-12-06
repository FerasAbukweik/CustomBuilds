import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, Subject } from 'rxjs';
import type { AdminOrderDTO } from '../../dtos/orders/admin-order.dto';
import { OrdersApiService } from '../api/orders-api.service';
import { AuthService } from './auth.service';
import { OrdersService } from './orders.service';

it('updates an order opened by link and restores its last confirmed stage on failure', async () => {
  const order: AdminOrderDTO = {
    id: 'order',
    version: 'placed',
    stage: 0,
    items: [],
    total: 15,
    delivery: 0,
    address: 'Amman',
    placedAt: '2026-12-01',
    customer: null,
  };
  const response = new Subject<string>();
  TestBed.configureTestingModule({
    providers: [
      {
        provide: AuthService,
        useValue: { account: signal({ id: 'shopper' }), ready: () => Promise.resolve() },
      },
      { provide: OrdersApiService, useValue: { get: () => of(order), advance: () => response } },
    ],
  });

  const store = TestBed.inject(OrdersService);
  TestBed.tick();
  await firstValueFrom(store.refreshOrder(order.id));
  const change = firstValueFrom(store.advance(order, { stage: 1 }));
  expect(store.findOrder(order.id)?.stage).toBe(1);
  response.next('confirmed');
  const confirmed = await change;
  expect(store.findOrder(order.id)?.version).toBe('confirmed');

  const rejected = firstValueFrom(store.advance(confirmed, { stage: 2 }));
  expect(store.findOrder(order.id)?.stage).toBe(2);
  response.error(new Error('Conflict'));
  await expect(rejected).rejects.toThrow('Conflict');
  expect(store.findOrder(order.id)).toEqual(confirmed);
  expect(store.orders()).toEqual([]);
});
