import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { afterEach, beforeEach, vi } from 'vitest';
import { OrdersApiService } from '../api/orders-api.service';
import { PageReadCache } from './page-read-cache';

describe('In-memory page reads', () => {
  const page = { taken: 0, sectionSize: 6 };
  const addressPage = { data: [{ id: 'address', text: 'Amman' }], totalCount: 1 };
  const addressUrl = '/api/orders/shipping-addresses?sectionSize=6&taken=0';
  let api: OrdersApiService;
  let network: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(OrdersApiService);
    network = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    network.verify();
  });

  it('shares pending reads, reuses the response, and expires it after five minutes', async () => {
    const clock = vi.spyOn(Date, 'now').mockReturnValue(0);
    const first = firstValueFrom(api.shippingAddresses(page));
    const second = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush(addressPage);

    expect(await first).toEqual(await second);
    expect(await firstValueFrom(api.shippingAddresses(page))).toEqual(addressPage);
    network.expectNone(addressUrl);

    clock.mockReturnValue(300_001);
    const expired = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush({ data: [], totalCount: 0 });
    expect((await expired).totalCount).toBe(0);
  });

  it('invalidates the relevant pages after a successful write, including pending reads', async () => {
    const earlier = firstValueFrom(api.shippingAddresses(page));
    const delayed = network.expectOne(addressUrl);
    const save = firstValueFrom(api.disableAddress('address'));
    network.expectOne('/api/orders/shipping-addresses/address/disable').flush(null);
    await save;

    delayed.flush(addressPage);
    const updated = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush({ data: [], totalCount: 0 });
    expect((await updated).totalCount).toBe(0);
    expect(await earlier).toEqual(await updated);
  });

  it('retries errors, keeps failed writes from replacing data and clears private reads on session change', async () => {
    const failed = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush(null, { status: 503, statusText: 'Unavailable' });
    await expect(failed).rejects.toBeDefined();

    const retry = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush(addressPage);
    await retry;
    const write = firstValueFrom(api.disableAddress('address'));
    network.expectOne('/api/orders/shipping-addresses/address/disable').flush(null, { status: 409, statusText: 'Conflict' });
    await expect(write).rejects.toBeDefined();
    expect(await firstValueFrom(api.shippingAddresses(page))).toEqual(addressPage);

    const pending = api.get('another-order').subscribe();
    const priorSession = network.expectOne('/api/orders/another-order');
    TestBed.inject(PageReadCache).clear();
    expect(priorSession.cancelled).toBe(true);
    expect(pending.closed).toBe(true);

    const nextUser = firstValueFrom(api.shippingAddresses(page));
    network.expectOne(addressUrl).flush({ data: [], totalCount: 0 });
    expect((await nextUser).data).toEqual([]);
  });
});
