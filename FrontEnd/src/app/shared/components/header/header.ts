import { HeaderSearch } from './components/header-search/header-search';
import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  ActivatedRoute,
  IsActiveMatchOptions,
  NavigationEnd,
  Router,
  RouterLink,
} from '@angular/router';
import { filter } from 'rxjs';

import { AuthService } from '../../../core/services/data/auth.service';
import { PlatformService } from '../../../core/services/local/platform.service';
import { controllersByType } from '../../../core/data/controller-platforms';
import { ControllerType } from '../../../core/models/controller-type';
import { AccountDialog } from '../account-dialog/account-dialog';
import { ThemeToggle } from '../theme-toggle/theme-toggle';
import { SegmentedControl } from '../segmented-control/segmented-control';
import type { SegmentedOption } from '../segmented-control/segmented-control.model';
import { NotificationService } from '../../../core/services/local/notification.service';
import { HeaderNotifications } from './components/header-notifications/header-notifications';
import { headerIcons } from './header-icons';

const exactMatch: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};
const sectionMatch = { ...exactMatch, paths: 'subset' } as const;

@Component({
  selector: 'cb-header',
  imports: [
    HeaderSearch,
    AccountDialog,
    HeaderNotifications,
    SegmentedControl,
    ThemeToggle,
    RouterLink,
  ],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class Header {
  private readonly auth = inject(AuthService);
  protected readonly isAdmin = this.auth.isAdmin;
  private readonly toast = inject(NotificationService);
  protected readonly accountEmail = this.auth.accountEmail;
  protected readonly showAccount = this.auth.signInDialogOpen;
  protected readonly platform = inject(PlatformService);
  private readonly router = inject(Router);
  private readonly navigationEnd = toSignal(
    this.router.events.pipe(filter((event) => event instanceof NavigationEnd)),
  );

  protected readonly platformOptions: readonly SegmentedOption<ControllerType>[] = Object.values(
    controllersByType,
  ).map(({ type, id, label }) => ({ id: type, label, icon: headerIcons[id === ControllerType.PS5 ? "playstation" : "xbox"] }));

  protected readonly navigationOptions = [
    { id: '/', label: 'Home', route: '/', icon: headerIcons.home },
    { id: '/customize', label: 'Customize', route: '/customize', icon: headerIcons.customize },
    {
      id: '/customize/designs',
      label: 'Designs',
      route: '/customize/designs',
      icon: headerIcons.designs,
    },
    {
      id: '/accessories',
      label: 'Accessories',
      route: '/accessories',
      icon: headerIcons.accessories,
    },
    { id: '/cart', label: 'Cart', route: '/cart', icon: headerIcons.cart },
    { id: '/orders', label: 'Orders', route: '/orders', icon: headerIcons.orders },
  ] as const satisfies readonly SegmentedOption[];

  protected readonly currentRoute = computed(() => {
    this.navigationEnd();
    return (
      this.navigationOptions.find(
        ({ route }) =>
          this.router.isActive(
            route,
            route === '/' || route === '/customize' ? exactMatch : sectionMatch,
          ) ||
          (route === '/orders' && this.router.isActive('/order', sectionMatch)),
      )?.id ?? null
    );
  });

  protected openAccountOrLogout(): void {
    if (this.accountEmail()) {
      this.auth.logout().subscribe({
        error: (error) => this.toast.showError(error, 'Could not log out. Try again.'),
      });
    } else {
      this.showAccount.set(true);
    }
  }

  constructor() {
    const params = toSignal(inject(ActivatedRoute).queryParamMap);
    effect(() => {
      if (params()?.get('login') === 'admin') this.showAccount.set(true);
    });
  }
}
