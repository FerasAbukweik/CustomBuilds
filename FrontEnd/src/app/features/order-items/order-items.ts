import { ControllerPreview } from '../../shared/components/controller-preview/controller-preview';
import { injectViewRequest } from '../../core/utils/view-request';
import { CurrencyPipe } from '@angular/common';
import {
  signal,
  Component,
  computed,
  effect,
  inject,
  linkedSignal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/data/auth.service';
import { OrderSignIn } from '../../shared/components/order-sign-in/order-sign-in';
import { OrdersService } from '../../core/services/data/orders.service';
import { StorefrontEmpty } from '../../shared/components/storefront-empty/storefront-empty';

@Component({
  selector: 'cb-order-items',
  imports: [ControllerPreview, OrderSignIn, StorefrontEmpty, RouterLink, CurrencyPipe],
  templateUrl: './order-items.html',
  styleUrl: './order-items.css',
})
export class OrderItems {
  protected readonly orderError = signal('');
  private readonly observe = injectViewRequest();
  protected readonly accountEmail = inject(AuthService).accountEmail;
  private readonly params = toSignal(inject(ActivatedRoute).paramMap);
  protected readonly orderService = inject(OrdersService);

  constructor() {
    effect((onCleanup) => {
      const id = this.params()?.get('orderId');
      if (!id || !this.accountEmail()) return;
      const sub = this.observe(
        this.orderService.refreshOrder(id),
        'Could not load the order.',
        this.orderError,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected readonly order = computed(() => {
    const id = this.params()?.get('orderId');
    return this.orderService.findOrder(id);
  });

  protected readonly selectedIndex = linkedSignal({
    source: () => this.order()?.id,
    computation: () => 0,
  });
}
