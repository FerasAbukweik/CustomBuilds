import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, Subject } from 'rxjs';
import { vi } from 'vitest';
import type { CartPageDTO } from '../../dtos/cart/cart-page.dto';
import type { CartItemDTO } from '../../dtos/cart/cart-item.dto';
import { AccessoriesApiService } from '../api/accessories-api.service';
import { CartApiService } from '../api/cart-api.service';
import { ControllerPartsApiService } from '../api/controller-parts-api.service';
import { AuthService } from './auth.service';
import { CartService } from './cart.service';

function cartPage(data: CartItemDTO[] = []): CartPageDTO {
  return {
    data,
    totalCount: data.length,
    subtotal: data.reduce((total, item) => total + item.price * item.qty, 0),
    itemCount: data.reduce((count, item) => count + item.qty, 0),
    unavailableCount: data.filter((item) => !item.enabled).length,
  };
}

describe('Cart account changes', () => {
  it.each([false, true])(
    'discards stale responses and queued additions (switch back: %s)',
    async (switchBack) => {
      const account = signal({ id: 'first' });
      const response = new Subject<CartItemDTO>();
      const add = vi.fn(() => response);
      TestBed.configureTestingModule({
        providers: [
          { provide: AuthService, useValue: { account, ready: () => Promise.resolve() } },
          { provide: CartApiService, useValue: { add, list: () => of(cartPage()) } },
          { provide: AccessoriesApiService, useValue: {} },
          { provide: ControllerPartsApiService, useValue: {} },
        ],
      });
      const store = TestBed.inject(CartService);
      await firstValueFrom(store.loadAccount(TestBed.inject(AuthService).account()?.id));
      const input = { accessoryId: 'case', quantity: 1 };
      const preview = { id: 'case', name: 'Case', price: 10, qty: 1, details: '', image: '' };
      TestBed.tick();
      await vi.waitFor(() => expect(store.loading()).toBe(false));
      const first = firstValueFrom(store.add(input, preview));
      const queued = firstValueFrom(store.add(input, preview));
      expect(store.items()[0].qty).toBe(2);
      await vi.waitFor(() => expect(add).toHaveBeenCalledTimes(1));

      account.set({ id: 'second' });
      const load = firstValueFrom(store.loadAccount('second'));
      if (switchBack) account.set({ id: 'first' });
      const reload = switchBack ? firstValueFrom(store.loadAccount('first')) : undefined;

      TestBed.tick();
      response.next({
        key: 'cart-item',
        enabled: true,
        id: 'case',
        name: 'Case',
        price: 10,
        qty: 1,
        details: '',
        image: '',
      });
      response.complete();

      expect(await first).toBe(false);
      expect(await queued).toBe(false);
      await Promise.all([load, reload]);
      expect(store.items()).toEqual([]);
      expect(add).toHaveBeenCalledTimes(1);
    },
  );

  it('uses the confirmed cart key when a quantity change is queued behind an addition', async () => {
    const added = new Subject<{ key: string; qty: number; price: number }>();
    const quantity = vi.fn(() => of(undefined));
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthService,
          useValue: { account: signal({ id: 'shopper' }), ready: () => Promise.resolve() },
        },
        { provide: CartApiService, useValue: { add: () => added, list: () => of(cartPage()), quantity } },
        { provide: AccessoriesApiService, useValue: {} },
        { provide: ControllerPartsApiService, useValue: {} },
      ],
    });

    const store = TestBed.inject(CartService);
    await firstValueFrom(store.loadAccount('shopper'));
    const item = { id: 'case', name: 'Case', price: 10, qty: 1, details: '', image: '' };
    const add = firstValueFrom(store.add({ accessoryId: item.id, quantity: 1 }, item));
    const change = firstValueFrom(store.quantity(store.items()[0].key, 3));
    await vi.waitFor(() => expect(added.observed).toBe(true));

    added.next({ key: 'saved-key', qty: 1, price: 12 });
    await Promise.all([add, change]);

    expect(quantity).toHaveBeenCalledWith('saved-key', 3);
    expect(store.items()).toEqual([{ ...item, key: 'saved-key', qty: 3, price: 12, enabled: true }]);
  });

  it('uses the full cart summary before loading later pages', async () => {
    const item: CartItemDTO = {
      key: 'line',
      id: 'case',
      name: 'Case',
      price: 10,
      qty: 1,
      details: '',
      image: '',
      enabled: false,
    };
    const first = { ...item, key: 'first', id: 'first', enabled: true };
    const summary = { totalCount: 2, subtotal: 20, itemCount: 2, unavailableCount: 1 };
    const list = vi.fn()
      .mockReturnValueOnce(of({ ...summary, data: [first] }))
      .mockReturnValueOnce(of({ ...summary, data: [item] }));
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { account: signal({ id: 'account' }), ready: () => Promise.resolve() } },
        { provide: CartApiService, useValue: { list } },
        { provide: AccessoriesApiService, useValue: {} },
        { provide: ControllerPartsApiService, useValue: {} },
      ],
    });

    const store = TestBed.inject(CartService);
    await firstValueFrom(store.loadAccount('account'));

    expect(list).toHaveBeenCalledOnce();
    expect(store.hasUnavailableItems()).toBe(true);
    expect(store.total()).toBe(20);
    expect(store.itemCount()).toBe(2);
    expect(store.items()).toEqual([first]);
    expect(store.hasMore()).toBe(true);

    await firstValueFrom(store.loadMore());
    expect(list).toHaveBeenLastCalledWith({ taken: 1, sectionSize: 12 }, '');
    expect(store.items()).toEqual([first, item]);
    expect(store.hasMore()).toBe(false);
  });

  it('shows queued quantities immediately and restores the last confirmed quantity on failure', async () => {
    const item = {
      key: 'line',
      enabled: true,
      id: 'case',
      name: 'Case',
      price: 10,
      qty: 1,
      details: '',
      image: '',
    };
    const list = vi.fn(() => of(cartPage([item])));
    const first = new Subject<void>();
    const second = new Subject<void>();
    const quantity = vi.fn().mockReturnValueOnce(first).mockReturnValueOnce(second);
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthService,
          useValue: { account: signal({ id: 'account' }), ready: () => Promise.resolve() },
        },
        { provide: CartApiService, useValue: { list, quantity } },
        { provide: AccessoriesApiService, useValue: {} },
        { provide: ControllerPartsApiService, useValue: {} },
      ],
    });
    const store = TestBed.inject(CartService);
    await firstValueFrom(store.loadAccount(TestBed.inject(AuthService).account()?.id));
    TestBed.tick();
    await vi.waitFor(() => expect(store.items()).toEqual([item]));

    const increase = firstValueFrom(store.quantity(item.key, 2));
    const remove = firstValueFrom(store.quantity(item.key, 0));
    expect(store.items()).toEqual([]);
    await vi.waitFor(() => expect(quantity).toHaveBeenCalledTimes(1));
    first.next();
    await increase;
    expect(store.items()).toEqual([]);
    await vi.waitFor(() => expect(quantity).toHaveBeenCalledTimes(2));
    second.error(new Error('conflict'));
    await expect(remove).rejects.toThrow('conflict');
    expect(store.items()).toEqual([{ ...item, qty: 2 }]);
    expect(store.total()).toBe(20);
    expect(list).toHaveBeenCalledTimes(1);
  });
});
