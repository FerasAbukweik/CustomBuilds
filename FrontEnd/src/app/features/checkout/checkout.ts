import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { Visable } from '../../shared/directives/visable/visable';
import { injectViewRequest } from '../../core/utils/view-request';
import { CheckoutSteps } from './components/checkout-steps/checkout-steps';
import { finalize, of, switchMap } from 'rxjs';
import { NotificationService } from '../../core/services/local/notification.service';
import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/data/auth.service';
import { OrdersService } from '../../core/services/data/orders.service';
import { CartService } from '../../core/services/data/cart.service';
import { AccountDialog } from '../../shared/components/account-dialog/account-dialog';
import { OrderSummary } from '../../shared/components/order-summary/order-summary';
import { StorefrontEmpty } from '../../shared/components/storefront-empty/storefront-empty';

@Component({
  selector: 'cb-checkout',
  imports: [LoadingIndicator, CheckoutSteps, AccountDialog, CurrencyPipe, OrderSummary, RouterLink, StorefrontEmpty, Visable],
  templateUrl: './checkout.html',
})
export class Checkout {
  private readonly observe = injectViewRequest();
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly orders = inject(OrdersService);
  private readonly router = inject(Router);
  protected readonly store = inject(CartService);
  private readonly accountId = computed(() => this.auth.account()?.id);
  protected readonly accountEmail = this.auth.accountEmail;
  protected readonly step = signal(1);
  protected readonly address = signal('');
  protected readonly delivery = signal(0);
  protected readonly showAuth = signal(false);
  protected readonly saving = signal(false);
  protected readonly orderError = signal('');
  protected readonly itemCount = this.store.itemCount;
  protected readonly pageError = signal('');

  protected loadMore(): void {
    this.observe(this.store.loadMore(), 'Could not load more cart items.', this.pageError);
  }
  protected readonly hasUnavailableItems = this.store.hasUnavailableItems;

  constructor() {
    void this.auth.ready().then(() => {
      if (!this.accountEmail() && this.itemCount() && !this.hasUnavailableItems()) {
        this.showAuth.set(true);
      }
    });
    effect(() => {
      this.accountId();
      this.step.set(1);
      this.address.set('');
      this.delivery.set(0);
      this.orderError.set('');
    });
  }

  protected finish(): void {
    if (this.hasUnavailableItems() || this.saving()) return;
    const accountId = this.auth.account()?.id;
    if (!accountId) {
      this.showAuth.set(true);
      return;
    }

    if (!this.itemCount()) return;

    this.saving.set(true);
    this.orderError.set('');

    this.store
      .checkout(() => this.orders.place(this.address(), this.delivery() > 0))
      .pipe(
        switchMap((order) =>
          order && this.auth.account()?.id === accountId
            ? this.router.navigate(['/order', order.id])
            : of(false),
        ),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        error: (error) => {
          if (this.auth.account()?.id === accountId)
            this.orderError.set(this.notifications.showError(error, 'Could not place your order.'));
        },
      });
  }
}
