import { ControllerPreview } from '../../../../shared/components/controller-preview/controller-preview';
import { injectViewRequest } from '../../../../core/utils/view-request';
import { AccessoryCatalogService } from '../../../../core/services/data/accessory-catalog.service';
import { CurrencyPipe } from '@angular/common';
import { effect, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DesignCatalogService } from '../../../../core/services/data/design-catalog.service';
import { PlatformService } from '../../../../core/services/local/platform.service';
import { AuthService } from '../../../../core/services/data/auth.service';
import { CartService } from '../../../../core/services/data/cart.service';
import { Visable } from '../../../../shared/directives/visable/visable';

@Component({
  selector: 'cb-cart-recommendations',
  imports: [ControllerPreview, CurrencyPipe, RouterLink, Visable],
  templateUrl: './cart-recommendations.html',
})
export class CartRecommendations {
  private readonly observe = injectViewRequest();
  private readonly catalog = inject(DesignCatalogService);
  private readonly platform = inject(PlatformService);
  private readonly auth = inject(AuthService);
  private readonly store = inject(CartService);
  private readonly data = inject(AccessoryCatalogService);
  private readonly accessories = this.data.items;
  protected readonly loadingAccessories = this.data.loading;
  protected readonly hasMoreAccessories = this.data.hasMore;

  protected readonly loadError = signal('');

  constructor() {
    effect((onCleanup) => {
      const account = this.auth.account()?.id;
      const platform = this.platform.controllerType();
      const request = this.observe(
        this.data.load(platform, false, '', account),
        'Could not load recommended accessories.',
        this.loadError,
      );
      onCleanup(() => request.unsubscribe());
    });
  }

  protected loadMoreAccessories() {
    this.observe(
      this.data.load(this.platform.controllerType(), true, '', this.auth.account()?.id),
      'Could not load recommended accessories.',
      this.loadError,
    );
  }

  protected readonly rows = computed(() => {
    const cart = this.store.items();
    const designs = this.catalog
      .designs()
      .map(({ id, name, preview }) => ({
        name,
        image: '',
        preview,
        route: '/customize',
        queryParams: { design: id },
        price: null,
      }))
      .filter((pick) => !cart.some((item) => !item.id && item.platform === pick.preview.platform &&
        pick.preview.options.length > 0 && pick.preview.options.every(({ part, id }) => item.optionIds?.[part] === id)));
    const accessories = this.accessories()
      .filter((pick) => pick.inCartQty === 0)
      .map(({ id, name, image, price }) => ({
        name,
        image,
        preview: undefined,
        price,
        route: '/accessories/' + id,
        queryParams: undefined,
      }));

    return [
      { title: 'Custom designs', route: '/customize/designs', items: designs },
      { title: 'Accessories', route: '/accessories', items: accessories },
    ].filter(
      (row) => row.items.length || (row.route === '/accessories' && this.hasMoreAccessories()),
    );
  });

  protected scrollRow(row: HTMLElement, direction: -1 | 1): void {
    const card = row.firstElementChild;
    if (!card) return;

    const gap = Number.parseFloat(getComputedStyle(row).columnGap);
    const behavior = matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth';
    row.scrollBy({ left: direction * (card.getBoundingClientRect().width + gap), behavior });
  }
}
