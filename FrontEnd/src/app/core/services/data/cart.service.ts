import { PageReadCache } from '../local/page-read-cache';
import { defer, firstValueFrom, of, type Observable } from 'rxjs';
import { NotificationService } from '../local/notification.service';
import { Injectable, computed, inject, signal } from '@angular/core';
import type { AddCartItemDTO } from '../../dtos/cart/add-cart-item.dto';
import type { CartSummary } from '../../models/cart-summary';
import type { CartItemDTO } from '../../dtos/cart/cart-item.dto';
import type { PartInventoryDTO } from '../../dtos/controllers/part-inventory.dto';
import type { Line } from '../../models/line';
import type { CartEdit } from '../../models/cart-edit';
import { controllerPlatforms } from '../../data/controller-platforms';
import { ControllerType } from '../../models/controller-type';
import { CartApiService } from '../api/cart-api.service';
import { AccessoryCatalogService } from './accessory-catalog.service';
import { ControllerPartsService } from './controller-parts.service';
import { AuthService } from './auth.service';

const cartKey = 'cb.cart';
const pageSize = 12;
const emptySummary: CartSummary = { subtotal: 0, itemCount: 0, unavailableCount: 0 };

function adjustSummary(summary: CartSummary, before?: CartItemDTO, after?: CartItemDTO): CartSummary {
  return {
    subtotal: summary.subtotal + (after ? after.price * after.qty : 0) - (before ? before.price * before.qty : 0),
    itemCount: summary.itemCount + (after?.qty ?? 0) - (before?.qty ?? 0),
    unavailableCount: summary.unavailableCount + Number(after?.enabled === false) - Number(before?.enabled === false),
  };
}

function lineId(line: Line): string {
  return JSON.stringify([line.platform, line.id, Object.entries(line.optionIds ?? {}).sort()]);
}

function read<T>(key: string, fallback: T): T {
  try {
    return JSON.parse(localStorage.getItem(key) ?? 'null') ?? fallback;
  } catch {
    return fallback;
  }
}

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly cache = inject(PageReadCache);
  private readonly notifications = inject(NotificationService);
  private readonly api = inject(CartApiService);
  private readonly accessories = inject(AccessoryCatalogService);
  private readonly parts = inject(ControllerPartsService);
  private readonly auth = inject(AuthService);
  private readonly accountId = computed(() => this.auth.account()?.id);
  private readonly state = signal<CartItemDTO[]>([]);
  private queue = Promise.resolve();
  private accountVersion = 0;
  private loadedAccountId?: string;
  private failedWrites = 0;
  private importedLegacy = false;

  private readonly edits = new Map<string, CartEdit>();
  readonly items = this.state.asReadonly();

  private readonly confirmedSummary = signal(emptySummary);
  private readonly summary = computed(() => {
    const rows = new Map(this.items().map((row) => [lineId(row), row]));
    let summary = this.confirmedSummary();
    for (const [id, edit] of this.edits) summary = adjustSummary(summary, edit.saved, rows.get(id));
    return summary;
  });
  readonly hasUnavailableItems = computed(() => this.summary().unavailableCount > 0);
  readonly total = computed(() => Math.max(0, this.summary().subtotal));
  readonly itemCount = computed(() => Math.max(0, this.summary().itemCount));
  readonly loading = signal(true);
  readonly loadingMore = signal(false);
  private readonly offset = signal(0);
  private readonly totalCount = signal(0);
  readonly hasMore = computed(() => this.offset() < this.totalCount());
  private search = '';
  private pageVersion = 0;
  private loadedGeneration?: symbol;

  loadAccount(id?: string, search = '') {
    return defer(() => {
      if (id && id === this.loadedAccountId && search === this.search
        && this.loadedGeneration === this.cache.generation('cart')) return of(undefined);

      this.loadedGeneration = undefined;
      if (id !== this.loadedAccountId) {
        this.loadedAccountId = id;
        this.accountVersion++;
        this.state.set([]);
        this.edits.clear();
        this.confirmedSummary.set(emptySummary);
      }
      this.search = search;
      this.pageVersion++;
      this.offset.set(0);
      this.totalCount.set(0);
      this.loadingMore.set(false);
      this.loading.set(true);
      if (id) return this.refresh();
      this.confirmedSummary.set(emptySummary);
      return this.auth.ready().then(() => {
        if (!this.accountId()) this.loading.set(false);
      });
    });
  }

  private refresh(): Promise<void> {
    this.loading.set(true);

    const version = this.pageVersion;
    return this.run(undefined, async (isCurrent) => {
      try {
        if (version !== this.pageVersion || !this.auth.account()) return;

        await this.fetchPage(0, isCurrent);
        if (!isCurrent()) return;
        await this.importLegacy(isCurrent);
      } catch (error) {
        if (isCurrent()) throw error;
      } finally {
        if (isCurrent() && version === this.pageVersion) this.loading.set(false);
      }
    });
  }

  loadMore() {
    return defer(() => {
      if (this.loading() || this.loadingMore() || !this.hasMore()) return of(undefined);

      const version = this.pageVersion;
      this.loadingMore.set(true);
      return this.run(undefined, async (isCurrent) => {
        try {
          if (version === this.pageVersion) await this.fetchPage(this.offset(), isCurrent, true);
        } finally {
          if (version === this.pageVersion) this.loadingMore.set(false);
        }
      });
    });
  }

  private async fetchPage(taken: number, isCurrent: () => boolean, append = false): Promise<void> {
    const version = this.pageVersion;
    const generation = this.cache.generation('cart');
    const page = await firstValueFrom(this.api.list({ taken, sectionSize: pageSize }, this.search));
    if (!isCurrent() || version !== this.pageVersion) return;

    this.confirmedSummary.set({
      subtotal: page.subtotal,
      itemCount: page.itemCount,
      unavailableCount: page.unavailableCount,
    });
    this.totalCount.set(page.totalCount);
    this.offset.set(page.data.length ? taken + page.data.length : page.totalCount);
    for (const item of page.data) {
      if (item.id && !this.edits.has(lineId(item))) this.accessories.setCartQuantity(item.id, item.qty);
    }
    this.setItems(page.data, append);
    if (!append) this.loadedGeneration = generation;
  }

  add(input: AddCartItemDTO, preview: Line) {
    return defer(() => {
      if (!this.accountId()) {
        this.auth.signInDialogOpen.set(true);
        return Promise.resolve(false);
      }

      const previous = this.state().find((row) => lineId(row) === lineId(preview));
      const draft = {
        ...preview,
        enabled: previous?.enabled ?? true,
        key: previous?.key ?? 'pending-' + crypto.randomUUID(),
        qty: (previous?.qty ?? (preview.id ? this.accessories.cartQuantity(preview.id) : undefined) ?? 0) + preview.qty,
      };

      return this.writeLine(
        draft,
        draft,
        async () => {
          const saved = await firstValueFrom(this.api.add(input));
          return { ...draft, ...saved, enabled: true };
        },
        'Added to cart',
        input.quantity,
      );
    });
  }

  quantity(key: string, quantity: number) {
    return defer(() => {
      const previous = this.state().find((row) => row.key === key);
      if (!this.accountId() || !previous) return of(false);

      const draft = quantity > 0 ? { ...previous, qty: quantity } : undefined;
      return this.writeLine(
        previous,
        draft,
        async (saved) => {
          if (!saved) throw new Error('This item is no longer in the cart.');

          await firstValueFrom(this.api.quantity(saved.key, quantity));
          return quantity > 0 ? { ...saved, qty: quantity } : undefined;
        },
        quantity ? 'Cart quantity updated' : 'Item removed from cart',
      );
    });
  }

  private writeLine(
    line: CartItemDTO,
    draft: CartItemDTO | undefined,
    write: (saved?: CartItemDTO) => Promise<CartItemDTO | undefined>,
    success: string,
    addedQuantity = 0,
  ): Promise<boolean> {
    const id = lineId(line);
    const edit = this.edits.get(id) ?? {
      saved: this.state().find((row) => lineId(row) === id),
      revision: 0,
    };
    const revision = ++edit.revision;
    this.edits.set(id, edit);
    this.replaceLine(id, draft);
    if (line.id) this.accessories.setCartQuantity(line.id, draft?.qty ?? 0);

    return this.run(false, async (isCurrent) => {
      try {
        const saved = await write(edit.saved);
        if (!isCurrent()) return false;

        const before = edit.saved ?? (saved && addedQuantity && saved.qty > addedQuantity
          ? { ...saved, qty: saved.qty - addedQuantity }
          : undefined);
        edit.saved = saved;
        this.confirmedSummary.update((summary) => adjustSummary(summary, before, saved));
        if (this.hasMore()) this.offset.set(0);
        this.notifications.show(success);
        return true;
      } catch (error) {
        if (isCurrent()) {
          this.failedWrites++;
          throw error;
        }
        return false;
      } finally {
        if (isCurrent() && revision === edit.revision) {
          this.replaceLine(id, edit.saved);
          this.edits.delete(id);
          if (line.id) this.accessories.setCartQuantity(line.id, edit.saved?.qty ?? (addedQuantity ? Math.max(0, line.qty - addedQuantity) : 0));
        }
      }
    });
  }

  private replaceLine(id: string, next?: CartItemDTO): void {
    this.state.update((rows) => {
      if (!next) return rows.filter((row) => lineId(row) !== id);
      if (rows.some((row) => lineId(row) === id))
        return rows.map((row) => (lineId(row) === id ? next : row));
      return [...rows, next];
    });
  }

  checkout<T>(place: () => Observable<T>) {
    return defer(() => {
      const failuresBeforeCheckout = this.failedWrites;
      return this.run<T | undefined>(undefined, async (isCurrent) => {
        if (this.failedWrites !== failuresBeforeCheckout) {
          const message = 'A cart change failed. Review your cart before placing the order.';
          throw new Error(message);
        }

        const before = this.state().filter((row) => !this.edits.has(lineId(row)));
        for (const edit of this.edits.values()) {
          if (edit.saved) before.push(edit.saved);
        }

        const summary = this.confirmedSummary();
        const offset = this.offset();
        const totalCount = this.totalCount();
        this.applyCart([]);
        this.confirmedSummary.set(emptySummary);
        this.offset.set(0);
        this.totalCount.set(0);
        try {
          const order = await firstValueFrom(place());
          if (!isCurrent()) return undefined;
          this.accessories.clearCartQuantities();
          this.notifications.show('Order placed');
          return order;
        } catch (error) {
          if (isCurrent()) {
            this.applyCart(before);
            this.confirmedSummary.set(summary);
            this.offset.set(offset);
            this.totalCount.set(totalCount);
          }
          throw error;
        }
      });
    });
  }

  private applyCart(records: CartItemDTO[], append = false) {
    const unchanged = records.filter((row) => !this.edits.has(lineId(row)));
    for (const [id, edit] of this.edits) {
      const confirmed = records.find((row) => lineId(row) === id);
      if (confirmed) edit.saved = confirmed;
    }
    this.state.update((rows) => {
      if (!append) return [...unchanged, ...rows.filter((row) => this.edits.has(lineId(row)))];

      const merged = new Map(rows.map((row) => [row.key, row]));
      for (const row of unchanged) merged.set(row.key, row);
      return [...merged.values()];
    });
  }

  private async run<T>(
    fallback: T,
    operation: (isCurrent: () => boolean) => Promise<T>,
  ): Promise<T> {
    const id = this.accountId();
    const version = this.accountVersion;
    const isCurrent = () => this.accountVersion === version && this.accountId() === id;

    await this.auth.ready();
    const next = this.queue.then(() => (isCurrent() ? operation(isCurrent) : fallback));
    this.queue = next.then(
      () => undefined,
      () => undefined,
    );
    return next;
  }

  private async legacyInput(
    line: Line,
    inventory: Map<ControllerType, Promise<PartInventoryDTO[]>>,
    legacy: Line[],
  ): Promise<AddCartItemDTO | undefined> {
    if (line.id) {
      const accessory = await firstValueFrom(
        this.accessories.get(line.id),
      );
      if (!accessory) return undefined;
      return { accessoryId: accessory.id, quantity: line.qty };
    }

    const platform = line.platform;
    if (!platform) return undefined;

    let request = inventory.get(platform);
    if (!request) {
      const positions = new Set(legacy.filter((item) => item.platform === platform && !item.id)
        .flatMap((item) => controllerPlatforms[platform].parts.flatMap((part, index) => {
          const position = item.selection?.[index];
          return position === undefined ? [] : [platform + ':' + part.name + '/' + position];
        })));
      request = firstValueFrom(this.parts.fetchParts(platform, [...positions]));
      inventory.set(platform, request);
    }

    const rows = await request;

    const optionsByPart = new Map(rows.map((part) => [part.key, part.options]));
    const selectedPartIds: string[] = [];
    for (const [index, part] of controllerPlatforms[platform].parts.entries()) {
      const options = optionsByPart.get(platform + ':' + part.name) ?? [];
      const savedId = line.optionIds?.[part.name];
      const option = savedId
        ? options.find(({ id }) => id === savedId)
          ?? options.find(({ position }) => position === line.selection?.[index])
        : options.find(({ position }) => position === line.selection?.[index]);
      if (!option) return undefined;
      selectedPartIds.push(option.id);
    }
    return { platform, selectedPartIds, quantity: line.qty };
  }

  private setItems(items: CartItemDTO[], append: boolean): void {
    this.applyCart(
      items.map((item) => {
        if (item.id || !item.platform || !item.layers) return item;

        const platform = controllerPlatforms[item.platform];
        const positions = new Map(item.layers.map(({ part, position }) => [part, position]));
        return {
          ...item,
          selection: platform.parts.map((part) => positions.get(part.name) ?? 0),
          image: platform.imagePreview.thumbnail,
        };
      }),
      append,
    );
  }

  private async importLegacy(isCurrent: () => boolean): Promise<void> {
    if (this.importedLegacy) return;

    this.importedLegacy = true;
    const stored = read<{ items: Line[] } | null>(cartKey, null)?.items ?? [
      ...read<Line[]>('cb.dualsense.items', []).map((item) => ({
        ...item,
        platform: item.platform ?? ControllerType.PS5,
      })),
      ...read<Line[]>('cb.items', []),
    ];
    const legacy = stored.map((line) => {
      const type: unknown = line.platform;
      const platform = type === 'playstation' ? ControllerType.PS5
        : type === 'xbox' ? ControllerType.Xbox : line.platform;
      return { ...line, platform };
    });
    if (!legacy.length) return;

    let pending = [...legacy];
    const inventory = new Map<ControllerType, Promise<PartInventoryDTO[]>>();
    for (const item of legacy) {
      if (!isCurrent()) return;
      try {
        const input = await this.legacyInput(item, inventory, legacy);
        if (!isCurrent()) return;
        if (!input) continue;

        const saved = await firstValueFrom(this.api.add(input));
        if (isCurrent()) {
          const names = item.platform
            ? controllerPlatforms[item.platform].parts.map((part) => part.name)
            : [];
          const optionIds = input.selectedPartIds
            ? Object.fromEntries(input.selectedPartIds.map((id, index) => [names[index], id]))
            : undefined;
          const line = { ...item, id: input.accessoryId, optionIds, ...saved, enabled: true };
          const id = lineId(line);
          if (line.id) this.accessories.setCartQuantity(line.id, line.qty);
          const prior = line.qty > input.quantity ? { ...line, qty: line.qty - input.quantity } : undefined;
          this.confirmedSummary.update((summary) => adjustSummary(summary, prior, line));
          if (this.hasMore()) this.offset.set(0);
          const edit = this.edits.get(id);
          if (edit) edit.saved = line;
          else this.replaceLine(id, line);
        }
        pending = pending.filter((line) => line !== item);
        localStorage.setItem(cartKey, JSON.stringify({ items: pending }));
        localStorage.removeItem('cb.dualsense.items');
        localStorage.removeItem('cb.items');
      } catch {
        // Leave failed items in the old cart for a retry on the next visit.
      }
    }

    if (!pending.length) {
      localStorage.removeItem(cartKey);
    } else if (isCurrent()) {
      throw new Error(
        'Some saved items could not be restored. Add them again from the catalog or customizer.',
      );
    }
  }
}
