import { PageReadCache } from '../local/page-read-cache';
import { defer, catchError, finalize, map, of, switchMap, tap, throwError } from 'rxjs';
import { CatalogList, saveCatalogChange } from '../../utils/catalog-list';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, linkedSignal, signal } from '@angular/core';
import { AccessoryDTO } from '../../dtos/accessories/accessory.dto';
import type { AccessoryInput } from '../../dtos/accessories/accessory-input.dto';
import { PlatformService } from '../local/platform.service';
import { ControllerType } from '../../models/controller-type';
import { AccessoriesApiService } from '../api/accessories-api.service';

@Injectable({ providedIn: 'root' })
export class AccessoryCatalogService {
  private readonly cache = inject(PageReadCache);
  private readonly api = inject(AccessoriesApiService);

  private readonly platform = inject(PlatformService);
  private readonly catalog = {
    [ControllerType.PS5]: new CatalogList<AccessoryDTO>(),
    [ControllerType.Xbox]: new CatalogList<AccessoryDTO>(),
  };
  private readonly searchCatalog = new CatalogList<AccessoryDTO>();
  private readonly quantities = linkedSignal({
    source: this.cache.session,
    computation: (): Record<string, number> => ({}),
  });
  private readonly pages = signal<Partial<Record<ControllerType, {
    generation: symbol;
    accountId?: string;
    taken: number;
    loading: boolean;
    hasMore: boolean;
  }>>>({});
  private searchKey = '';
  private searchTaken = 0;
  readonly searchLoading = signal(false);
  readonly searchHasMore = signal(true);

  readonly items = computed(() =>
    this.withQuantities(this.catalog[this.platform.controllerType()].rows()),
  );
  readonly searchItems = computed(() => this.withQuantities(this.searchCatalog.rows()));
  readonly loading = computed(() => this.pages()[this.platform.controllerType()]?.loading ?? false);
  readonly hasMore = computed(() => this.pages()[this.platform.controllerType()]?.hasMore ?? true);

  load(platform: ControllerType, append = false, search = '', accountId?: string) {
    if (search) return this.loadSearch(platform, append, search, accountId);

    return defer(() => {
      const generation = this.cache.generation('accessories');
      const current = this.pages()[platform];
      const page = current?.generation === generation && current.accountId === accountId ? current : undefined;
      if (page?.loading || (page && (!append || !page.hasMore))) return of(undefined);

      const taken = page?.taken ?? 0;
      const updatePage = (nextTaken: number, hasMore: boolean, loading: boolean) =>
        this.pages.update((pages) => ({ ...pages, [platform]: { generation, accountId, taken: nextTaken, hasMore, loading } }));

      updatePage(taken, true, true);
      const request = this.api.preview(platform, { taken, sectionSize: 20 }).pipe(
        map(({ data, totalCount }) => {
          const next = taken + data.length;
          updatePage(next, data.length > 0 && next < totalCount, true);
          return data;
        }),
      );
      return this.catalog[platform].load(request, taken > 0).pipe(
        finalize(() => {
          const latest = this.pages()[platform];
          if (latest?.generation === generation && latest.accountId === accountId) {
            // A cancelled initial request must be eligible to run again.
            this.pages.update((pages) => ({
              ...pages, [platform]: latest.taken === taken && latest.hasMore && taken === 0
                ? undefined
                : { ...latest, loading: false },
            }));
          }
        }),
      );
    });
  }

  private loadSearch(platform: ControllerType, append: boolean, search: string, accountId?: string) {
    return defer(() => {
      const key = JSON.stringify([platform, accountId, search]);
      if (append && this.searchKey === key && (this.searchLoading() || !this.searchHasMore()))
        return of(undefined);

      const taken = append && this.searchKey === key ? this.searchTaken : 0;
      this.searchKey = key;
      this.searchLoading.set(true);

      return this.searchCatalog.load(this.api.preview(platform, { taken, sectionSize: 20 }, search).pipe(
        map(({ data, totalCount }) => {
          if (key === this.searchKey) {
            this.searchTaken = taken + data.length;
            this.searchHasMore.set(data.length > 0 && this.searchTaken < totalCount);
          }
          return data;
        }),
      ), taken > 0).pipe(finalize(() => {
        if (key === this.searchKey) this.searchLoading.set(false);
      }));
    });
  }

  cartQuantity(id: string): number | undefined {
    return this.quantities()[id]
      ?? Object.values(this.catalog).flatMap((list) => list.rows()).find((item) => item.id === id)?.inCartQty
      ?? this.searchCatalog.rows().find((item) => item.id === id)?.inCartQty;
  }

  setCartQuantity(id: string, quantity: number): void {
    this.quantities.update((current) => ({ ...current, [id]: quantity }));
  }

  clearCartQuantities(): void {
    const ids = Object.values(this.catalog).flatMap((list) => list.rows().map(({ id }) => id));
    const searchIds = this.searchCatalog.rows().map(({ id }) => id);
    this.quantities.set(Object.fromEntries([...ids, ...searchIds, ...Object.keys(this.quantities())].map((id) => [id, 0])));
  }

  private withQuantities(rows: AccessoryDTO[]): AccessoryDTO[] {
    const quantities = this.quantities();
    return rows.filter((item) => item.enabled).map((item) => quantities[item.id] === undefined
      ? item
      : { ...item, inCartQty: quantities[item.id] });
  }

  readonly detail = signal<AccessoryDTO | undefined>(undefined);
  readonly related = signal<AccessoryDTO[]>([]);
  readonly loadingDetail = signal(false);

  loadDetail(id: string) {
    return defer(() => {
      this.detail.set(undefined);
      this.related.set([]);
      this.loadingDetail.set(true);
      return this.get(id).pipe(
        tap((item) => {
          this.detail.set(item);
          this.loadingDetail.set(false);
        }),
        switchMap((item) =>
          item
            ? this.preview(item.platform, 4).pipe(
                map((rows) => rows.filter((row) => row.id !== id).slice(0, 3)),
              )
            : of([]),
        ),
        tap((rows) => this.related.set(rows)),
        finalize(() => this.loadingDetail.set(false)),
      );
    });
  }

  private loadedItems(platform: ControllerType) {
    const page = this.pages()[platform];
    if (page?.generation === this.cache.generation('accessories') && (page.taken > 0 || !page.hasMore)) {
      return this.withQuantities(this.catalog[platform].rows());
    }
    return undefined;
  }

  private preview(platform: ControllerType, limit: number) {
    const loaded = this.loadedItems(platform);
    if (loaded && (loaded.length >= limit || !this.pages()[platform]?.hasMore)) return of(loaded.slice(0, limit));

    return this.api
      .preview(platform, { taken: 0, sectionSize: limit })
      .pipe(map(({ data }) => data));
  }

  get(id: string) {
    for (const platform of [ControllerType.PS5, ControllerType.Xbox]) {
      const found = this.loadedItems(platform)?.find((item) => item.id === id);
      if (found) return of(found);
    }
    return this.api.get(id).pipe(
      catchError((error) =>
        error instanceof HttpErrorResponse && error.status === 404
          ? of(undefined)
          : throwError(() => error),
      ),
    );
  }

  loadAdminPage(page: LazyRequestDTO, search: string) {
    return this.api.adminPage(page, search);
  }

  add(product: AccessoryInput, image?: File | null) {
    const draft: AccessoryDTO = { ...product, id: crypto.randomUUID(), enabled: true, version: '', inCartQty: 0 };
    return saveCatalogChange(draft, this.api.create(product, image), this.catalog[draft.platform]);
  }

  update(previous: AccessoryDTO, product: AccessoryInput, image?: File | null) {
    const draft = {
      ...previous,
      ...product,
      image: image === null ? '' : product.image,
    };
    const request = this.api
      .update(previous, product, image)
      .pipe(map((saved) => ({ ...draft, ...saved })));
    return saveCatalogChange(draft, request, this.catalog[draft.platform]);
  }

  setEnabled(previous: AccessoryDTO, enabled: boolean) {
    const draft = { ...previous, enabled };
    const request = this.api
      .setAvailability(previous, enabled)
      .pipe(map((version) => ({ ...draft, version })));
    return saveCatalogChange(draft, request, this.catalog[draft.platform]);
  }
}
