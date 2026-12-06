import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { injectViewRequest } from '../../core/utils/view-request';
import { CurrencyPipe } from '@angular/common';
import { StorefrontEmpty } from '../../shared/components/storefront-empty/storefront-empty';
import { Component, inject, effect, signal } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { CartService } from '../../core/services/data/cart.service';
import { PlatformService } from '../../core/services/local/platform.service';
import { toSignal } from '@angular/core/rxjs-interop';
import { AccessoryCatalogService } from '../../core/services/data/accessory-catalog.service';

@Component({
  selector: 'cb-detail',
  imports: [LoadingIndicator, CurrencyPipe, StorefrontEmpty, RouterLink],
  templateUrl: './detail.html',
  styleUrl: './detail.css',
})
export class Detail {
  protected readonly cartError = signal('');
  private readonly observe = injectViewRequest();
  readonly platform = inject(PlatformService);
  readonly data = this.platform.data;
  route = inject(ActivatedRoute);
  id = toSignal(this.route.paramMap);
  private readonly catalog = inject(AccessoryCatalogService);
  readonly p = this.catalog.detail;
  readonly related = this.catalog.related;
  protected readonly loading = this.catalog.loadingDetail;

  constructor() {
    effect((onCleanup) => {
      const id = this.id()?.get('id');
      if (!id) return;

      this.qty.set(1);
      this.added.set(false);
      this.close.set(false);
      const sub = this.observe(
        this.catalog.loadDetail(id),
        'Could not load the accessory.',
        undefined,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  qty = signal(1);
  close = signal(false);
  added = signal(false);
  store = inject(CartService);

  setQuantity(input: HTMLInputElement): void {
    const value = input.valueAsNumber;
    this.qty.set(Number.isFinite(value) ? Math.max(1, Math.floor(value)) : 1);
    input.value = String(this.qty());
  }

  add() {
    const p = this.p();
    if (p) {
      this.observe(
        this.store.add(
          {
            accessoryId: p.id,
            quantity: this.qty(),
          },
          { ...p, details: p.category, qty: this.qty() },
        ),
        'Could not add the item to your cart.',
        this.cartError,
        (saved) => this.added.set(saved),
      );
    }
  }
}
