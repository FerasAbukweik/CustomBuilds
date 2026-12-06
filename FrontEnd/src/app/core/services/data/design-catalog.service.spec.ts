import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import type { ControllerDesignDTO } from '../../dtos/controllers/controller-design.dto';
import { ControllerType } from '../../models/controller-type';
import { PlatformService } from '../local/platform.service';
import { DesignCatalogService } from './design-catalog.service';

it('shares the first design and resumes paging for the selected controller', async () => {
  localStorage.removeItem('cb.platform');
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });

  const catalog = TestBed.inject(DesignCatalogService);
  const http = TestBed.inject(HttpTestingController);
  const platform = TestBed.inject(PlatformService);
  const featured: ControllerDesignDTO = {
    id: 'featured',
    preview: { platform: ControllerType.PS5, options: [] },
    name: 'Featured',
    description: '',
    available: true,
    price: 50,
    published: true,
    selected: true,
    version: 'original',
  };

  const first = firstValueFrom(catalog.featured());
  const initial = http.expectOne((request) => request.url === '/api/designs');
  expect(initial.request.params.get('taken')).toBe('0');
  expect(initial.request.params.get('sectionSize')).toBe('1');
  initial.flush({ totalCount: 2, data: [featured] });
  await first;

  expect(catalog.designs()).toEqual([featured]);
  await firstValueFrom(catalog.featured());
  http.expectNone((request) => request.url === '/api/designs');

  const rest = firstValueFrom(catalog.load());
  const next = http.expectOne((request) => request.url === '/api/designs');
  expect(next.request.params.get('taken')).toBe('1');
  expect(next.request.params.get('sectionSize')).toBe('12');
  next.flush({ totalCount: 2, data: [{ ...featured, id: 'next', selected: false }] });
  await rest;
  expect(catalog.designs().map(({ id }) => id)).toEqual(['featured', 'next']);
  expect(catalog.hasMore()).toBe(false);

  try {
    platform.select(ControllerType.Xbox);
    const xbox = firstValueFrom(catalog.featured());
    const xboxPage = http.expectOne((request) => request.url === '/api/designs');
    expect(xboxPage.request.params.get('platform')).toBe('2');
    expect(xboxPage.request.params.get('taken')).toBe('0');
    xboxPage.flush({ totalCount: 0, data: [] });
    await xbox;
    expect(catalog.designs()).toEqual([]);
  } finally {
    localStorage.removeItem('cb.platform');
  }
  http.verify();
});

it('keeps the next page for scrolling when returning to a partially loaded list', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const catalog = TestBed.inject(DesignCatalogService);
  const network = TestBed.inject(HttpTestingController);
  const first = firstValueFrom(catalog.load(ControllerType.PS5));
  network.expectOne((req) => req.params.get('taken') === '0').flush({ totalCount: 3, data: [{ id: 'one' }] });
  await first;

  await firstValueFrom(catalog.load(ControllerType.PS5));
  network.expectNone((req) => req.url === '/api/designs');
  const next = firstValueFrom(catalog.load(ControllerType.PS5, true));
  network.expectOne((req) => req.params.get('taken') === '1').flush({ totalCount: 3, data: [{ id: 'two' }] });
  await next;
  network.verify();
});
