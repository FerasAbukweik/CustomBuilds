import { firstValueFrom, Subject, switchMap } from 'rxjs';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AdminAccessoriesDataService } from './admin-accessories-data.service';
import { AccessoryCatalogService } from './accessory-catalog.service';

describe('Accessory data services', () => {
  it('uses the number of distinct loaded products for the next page and reuses page zero when the list is reopened', async () => {
    TestBed.configureTestingModule({
      providers: [AdminAccessoriesDataService, provideHttpClient(), provideHttpClientTesting()],
    });
    const admin = TestBed.inject(AdminAccessoriesDataService);
    const network = TestBed.inject(HttpTestingController);
    const respond = (taken: number, ids: string[]) =>
      network
        .expectOne(
          (request) =>
            request.url === '/api/accessories/admin' &&
            request.params.get('taken') === String(taken),
        )
        .flush({ data: ids.map((id) => ({ id })), totalCount: 4 });

    const first = firstValueFrom(admin.loadMore());
    respond(0, ['a', 'b']);
    await first;
    const second = firstValueFrom(admin.loadMore());
    respond(2, ['b', 'c']);
    await second;
    const last = firstValueFrom(admin.loadMore());
    respond(3, ['d']);
    await last;
    expect(admin.remaining()).toBe(0);

    admin.reset('');
    await firstValueFrom(admin.loadMore());
    network.expectNone((request) => request.url === '/api/accessories/admin');
    expect(admin.products().map((item) => item.id)).toEqual(['a', 'b']);
    network.verify();
  });

  it('updates admin and storefront state before the response and rolls both back on rejection', async () => {
    TestBed.configureTestingModule({
      providers: [AdminAccessoriesDataService, provideHttpClient(), provideHttpClientTesting()],
    });

    const network = TestBed.inject(HttpTestingController);
    const admin = TestBed.inject(AdminAccessoriesDataService);
    const catalog = TestBed.inject(AccessoryCatalogService);
    const item = {
      id: 'grip',
      platform: 1 as const,
      name: 'Grip',
      price: 4,
      image: 'assets/grip.webp',
      category: 'Grips',
      enabled: true,
      inCartQty: 0,
      version: 'original',
    };

    const initial = Promise.all([firstValueFrom(catalog.load(1)), firstValueFrom(admin.loadMore())]);
    network.expectOne((request) => request.url === '/api/accessories').flush({ data: [item], totalCount: 1 });
    network
      .expectOne((request) => request.url === '/api/accessories/admin')
      .flush({ data: [item], totalCount: 1 });
    await initial;

    const pending = firstValueFrom(admin.toggle(item));
    expect(admin.products()[0].enabled).toBe(false);
    expect(catalog.items()).toEqual([]);

    network
      .expectOne({ method: 'PATCH', url: '/api/accessories/grip/availability' })
      .flush({}, { status: 409, statusText: 'Conflict' });
    await expect(pending).rejects.toBeDefined();

    expect(admin.products()).toEqual([item]);
    expect(catalog.items()).toEqual([item]);

    const choices = new Subject<string>();
    const selection = choices.pipe(switchMap((id) => catalog.get(id))).subscribe();
    choices.next('old');
    const stale = network.expectOne('/api/accessories/old');
    choices.next('current');
    expect(stale.cancelled).toBe(true);
    network.expectOne('/api/accessories/current').flush(item);
    selection.unsubscribe();

    const mutation = admin.toggle(item);
    expect(admin.products()[0].enabled).toBe(true);
    const edit = mutation.subscribe();
    const cancelled = network.expectOne({
      method: 'PATCH',
      url: '/api/accessories/grip/availability',
    });
    edit.unsubscribe();
    expect(cancelled.cancelled).toBe(true);
    expect(admin.products()).toEqual([item]);
    expect(catalog.items()).toEqual([item]);

    const retry = firstValueFrom(admin.toggle(item));
    network
      .expectOne({ method: 'PATCH', url: '/api/accessories/grip/availability' })
      .flush('confirmed');
    await retry;

    expect(admin.products()[0]).toEqual({ ...item, enabled: false, version: 'confirmed' });
    expect(catalog.items()).toEqual([]);
    network.verify();
  });
});
