import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { AuthService } from './core/services/data/auth.service';
import { CartService } from './core/services/data/cart.service';
import { OrderNotificationsService } from './core/services/data/order-notifications.service';
import { injectViewRequest } from './core/utils/view-request';
import { Notification } from './shared/components/notification/notification';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Notification],
  templateUrl: './app.html',
})
export class App {
  constructor() {
    inject(OrderNotificationsService);
    const auth = inject(AuthService);
    const cart = inject(CartService);
    const observe = injectViewRequest();
    const accountId = computed(() => auth.account()?.id);

    const router = inject(Router);
    const cartSearch = toSignal(router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => {
        const [path] = event.urlAfterRedirects.split(/[?#]/);
        if (path === '/checkout') return '';
        if (path !== '/cart') return null;

        const query = router.parseUrl(event.urlAfterRedirects).queryParams['q'];
        return typeof query === 'string' ? query.trim().slice(0, 100) : '';
      }),
    ), { initialValue: null });

    effect((onCleanup) => {
      const search = cartSearch();
      if (search === null) return;

      const request = observe(cart.loadAccount(accountId(), search), 'Could not load your cart.');
      onCleanup(() => request.unsubscribe());
    });
  }
}
