import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { Visable } from '../../shared/directives/visable/visable';
import { CartLine } from './components/cart-line/cart-line';
import { controllerPlatforms } from '../../core/data/controller-platforms';
import { injectViewRequest } from '../../core/utils/view-request';
import { StorefrontEmpty } from '../../shared/components/storefront-empty/storefront-empty';
import { signal, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CartService } from '../../core/services/data/cart.service';
import type { Line } from '../../core/models/line';
import { AuthService } from '../../core/services/data/auth.service';
import { PlatformService } from '../../core/services/local/platform.service';
import { ControllerBuilderService } from '../../core/services/data/controller-builder.service';
import { OrderSummary } from '../../shared/components/order-summary/order-summary';
import { CartRecommendations } from './components/cart-recommendations/cart-recommendations';

@Component({
  selector: 'cb-cart',
  imports: [LoadingIndicator, CartLine, StorefrontEmpty, RouterLink, CartRecommendations, OrderSummary, Visable],
  templateUrl: './cart.html',
  styleUrl: './cart.css',
})
export class Cart {
  protected readonly cartError = signal('');
  private readonly observe = injectViewRequest();
  store = inject(CartService);
  protected readonly auth = inject(AuthService);

  private readonly platform = inject(PlatformService);
  private readonly builder = inject(ControllerBuilderService);

  protected openBuild(line: Line): void {
    if (line.id || !line.platform || !line.selection?.length) return;

    this.platform.select(controllerPlatforms[line.platform].type);
    this.builder.saveDraft(line.selection);
    void this.router.navigate(['/customize']);
  }


  protected readonly hasUnavailableItems = this.store.hasUnavailableItems;
  protected readonly itemCount = this.store.itemCount;

  protected loadMore(): void {
    this.observe(this.store.loadMore(), 'Could not load more cart items.', this.cartError);
  }

  protected quantity(key: string, quantity: number) {
    this.observe(this.store.quantity(key, quantity), 'Could not update your cart.', this.cartError);
  }

  router = inject(Router);
}
