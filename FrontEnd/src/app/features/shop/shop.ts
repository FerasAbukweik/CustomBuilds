import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { Visable } from '../../shared/directives/visable/visable';
import { injectViewRequest } from '../../core/utils/view-request';
import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal, computed, effect } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/services/data/auth.service';
import { CartService } from '../../core/services/data/cart.service';
import { PlatformService } from '../../core/services/local/platform.service';

import { AccessoryCatalogService } from '../../core/services/data/accessory-catalog.service';
import type { AccessoryDTO } from '../../core/dtos/accessories/accessory.dto';

@Component({
  selector: 'cb-shop',
  imports: [LoadingIndicator, CurrencyPipe, RouterLink, Visable],
  templateUrl: './shop.html',
  styleUrl: './shop.css',
})
export class Shop {
  private readonly observe = injectViewRequest();
  protected readonly catalog = inject(AccessoryCatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly store = inject(CartService);
  readonly platform = inject(PlatformService);
  readonly data = this.platform.data;
  private readonly auth = inject(AuthService);
  private readonly records = computed(() => this.query() ? this.catalog.searchItems() : this.catalog.items());
  protected readonly hasMore = computed(() => this.query() ? this.catalog.searchHasMore() : this.catalog.hasMore());
  protected readonly loading = computed(() => this.query() ? this.catalog.searchLoading() : this.catalog.loading());
  readonly error = signal('');
  readonly accessories = computed(() =>
    this.records().filter((item) => item.platform === this.platform.data().id),
  );

  private readonly params = toSignal(this.route.queryParamMap);
  readonly query = computed(() => this.params()?.get('q')?.trim().slice(0, 100) ?? '');
  group = signal('All');
  sort = signal(false);
  groups = computed(() => ['All', ...new Set(this.accessories().map((p) => p.category))]);
  products = computed(() => {
    const list = this.accessories().filter(
      (p) => this.group() === 'All' || this.group() === p.category,
    );
    return this.sort() ? list.sort((a, b) => a.price - b.price) : list;
  });

  addToCart(product: AccessoryDTO) {
    this.observe(
      this.store.add(
        { accessoryId: product.id, quantity: 1 },
        { ...product, details: product.category, qty: 1 },
      ),
      'Could not add the accessory to your cart.',
    );
  }

  protected loadMore(append = true): void {
    this.observe(this.catalog.load(this.platform.controllerType(), append, this.query(), this.auth.account()?.id), 'Could not load accessories.', this.error);
  }

  constructor() {
    effect((onCleanup) => {
      const search = this.query();
      this.group.set('All');
      const sub = this.observe(this.catalog.load(this.platform.controllerType(), false, search, this.auth.account()?.id), 'Could not load accessories.', this.error);
      onCleanup(() => sub.unsubscribe());
    });
  }
}
