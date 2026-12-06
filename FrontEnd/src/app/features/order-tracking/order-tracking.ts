import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { ControllerPreview } from '../../shared/components/controller-preview/controller-preview';
import { TrackedOrderSummary } from './components/tracked-order-summary/tracked-order-summary';
import { OrderStatus } from '../../core/models/order-status';
import { finalize } from 'rxjs';
import { injectViewRequest } from '../../core/utils/view-request';
import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  Component,
  computed,
  effect,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/data/auth.service';
import { OrderSignIn } from '../../shared/components/order-sign-in/order-sign-in';
import { OrdersService } from '../../core/services/data/orders.service';
import { StorefrontEmpty } from '../../shared/components/storefront-empty/storefront-empty';
import { orderStatuses, orderStatusText } from '../../core/utils/order-tracking.data';
import { Visable } from '../../shared/directives/visable/visable';

@Component({
  selector: 'cb-order-tracking',
  imports: [
    LoadingIndicator,
    ControllerPreview,
    TrackedOrderSummary,
    OrderSignIn,
    CurrencyPipe,
    DatePipe,
    RouterLink,
    StorefrontEmpty,
    Visable,
  ],
  templateUrl: './order-tracking.html',
})
export class OrderTracking {
  protected readonly orderError = signal('');
  private readonly observe = injectViewRequest();
  protected readonly accountEmail = inject(AuthService).accountEmail;
  private readonly route = inject(ActivatedRoute);
  private readonly params = toSignal(this.route.paramMap);
  private readonly query = toSignal(this.route.queryParamMap);
  protected readonly search = computed(() => this.query()?.get('q')?.trim().slice(0, 100) ?? '');
  protected readonly orderService = inject(OrdersService);
  private readonly savedOrders = this.orderService.orders;
  protected readonly loadingOrders = signal(true);

  constructor() {
    effect((onCleanup) => {
      const search = this.search();
      if (this.id() || !this.accountEmail()) return;

      this.orderService.setSearch(search);
      const sub = this.observe(this.orderService.loadMoreOrders(false), 'Could not load orders.', this.orderError);
      onCleanup(() => sub.unsubscribe());
    });


    effect((onCleanup) => {
      const id = this.id();
      if (!this.accountEmail() || !id) return;

      this.orderError.set('');
      this.loadingOrders.set(false);
      if (!/^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(id) && !/^[\da-f]{32}$/i.test(id))
        return;

      this.loadingOrders.set(true);
      const request = this.orderService.refreshOrder(id);
      const sub = this.observe(
        request.pipe(finalize(() => this.loadingOrders.set(false))),
        'Could not load orders.',
        this.orderError,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected loadMore() {
    this.observe(
      this.orderService.loadMoreOrders(),
      'Could not load more orders.',
      this.orderError,
    );
  }

  protected readonly id = computed(() => this.params()?.get('id'));
  protected readonly orders = this.savedOrders;
  protected readonly order = computed(() => this.orderService.findOrder(this.id()));
  protected readonly OrderStatus = OrderStatus;
  protected readonly orderStatusText = orderStatusText;
  protected readonly orderStatuses = orderStatuses;
  protected readonly shipment = computed(() => {
    const order = this.order();
    if (!order?.trackingNumber) return undefined;

    return { carrier: order.carrier, trackingNumber: order.trackingNumber };
  });
  protected readonly copyFeedback = linkedSignal({ source: this.id, computation: () => '' });

  protected async copyTrackingNumber(): Promise<void> {
    const shipment = this.shipment();
    if (!shipment) return;

    try {
      await navigator.clipboard.writeText(shipment.trackingNumber);
      this.copyFeedback.set('Copied!');
    } catch {
      this.copyFeedback.set('Copy unavailable. Select the tracking number to copy it.');
    }
  }
}
