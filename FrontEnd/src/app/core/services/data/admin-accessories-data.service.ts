import { rollbackOnFailure } from '../../utils/rollback-on-failure';
import { appendPage } from '../../utils/append-page';
import { catchError, defer, EMPTY, finalize, map, of, tap, throwError } from 'rxjs';
import { Injectable, inject, signal } from '@angular/core';
import { AccessoryCatalogService } from './accessory-catalog.service';
import type { AccessoryDTO } from '../../dtos/accessories/accessory.dto';
import type { AccessoryInput } from '../../dtos/accessories/accessory-input.dto';

const sectionSize = 12;

@Injectable()
export class AdminAccessoriesDataService {
  private readonly catalog = inject(AccessoryCatalogService);
  readonly products = signal<AccessoryDTO[]>([]);
  readonly remaining = signal(0);
  readonly loading = signal(false);
  readonly loaded = signal(false);
  private request = 0;
  private search = '';

  reset(search: string) {
    this.request++;
    this.search = search;
    this.products.set([]);
    this.remaining.set(0);
    this.loading.set(false);
    this.loaded.set(false);
  }

  loadMore() {
    return defer(() => {
      if (this.loading() || (this.loaded() && this.remaining() === 0)) return of(undefined);

      return this.loadPage();
    });
  }

  private loadPage() {
    return defer(() => {
      const taken = this.products().length;
      const request = ++this.request;
      this.loading.set(true);

      return this.catalog.loadAdminPage({ taken, sectionSize }, this.search).pipe(
        tap(({ data, totalCount }) => {
          if (request !== this.request) return;

          this.loaded.set(true);
          this.products.update((products) => appendPage(products, data));
          this.remaining.set(
            this.products().length > taken ? Math.max(0, totalCount - this.products().length) : 0,
          );
        }),
        catchError((error: unknown) =>
          request === this.request ? throwError(() => error) : EMPTY,
        ),
        finalize(() => {
          if (request === this.request) this.loading.set(false);
        }),
      );
    });
  }

  save(editing: AccessoryDTO | 'new', product: AccessoryInput, image?: File | null) {
    return defer(() => {
      const before = this.products();
      const remaining = this.remaining();
      const request = this.request;
      const draft: AccessoryDTO =
        editing === 'new'
          ? { ...product, id: crypto.randomUUID(), version: '', enabled: true, inCartQty: 0 }
          : { ...editing, ...product };
      const term = this.search.toLowerCase();
      const matches = [draft.name, draft.category].some((value) =>
        value.toLowerCase().includes(term),
      );
      const compare = (a: AccessoryDTO, b: AccessoryDTO) =>
        a.name.localeCompare(b.name) || a.id.localeCompare(b.id);
      const lastLoaded = before.at(-1);
      const rows = before.filter((row) => row.id !== draft.id);
      if (matches && (!remaining || !lastLoaded || compare(draft, lastLoaded) <= 0))
        rows.push(draft);
      else if (matches) this.remaining.update((count) => count + 1);
      const remainingDelta = this.remaining() - remaining;
      this.products.set(rows.sort(compare));

      return (
        editing === 'new' ? this.catalog.add(product, image) : this.catalog.update(editing, product, image)
      ).pipe(
        map((saved) => {
          this.products.update((items) => items.map((row) => (row === draft ? saved : row)));
        }),
        rollbackOnFailure(() => {
          if (request === this.request) {
            this.products.update((items) => {
              const restored = items.filter((item) => item !== draft);
              if (editing !== 'new' && before.includes(editing)) restored.push(editing);
              return restored.sort(compare);
            });
            this.remaining.update((count) => count - remainingDelta);
          }
        }),
      );
    });
  }

  toggle(product: AccessoryDTO) {
    return defer(() => {
      const draft = { ...product, enabled: !product.enabled };
      const replace = (from: AccessoryDTO, to: AccessoryDTO) =>
        this.products.update((rows) => rows.map((row) => (row === from ? to : row)));
      replace(product, draft);

      return this.catalog.setEnabled(product, draft.enabled).pipe(
        map((saved) => {
          replace(draft, saved);
        }),
        rollbackOnFailure(() => {
          replace(draft, product);
        }),
      );
    });
  }
}
