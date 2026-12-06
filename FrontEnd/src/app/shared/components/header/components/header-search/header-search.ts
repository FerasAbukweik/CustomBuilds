import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

const searchPages: Record<string, string> = {
  '/accessories': 'accessories',
  '/customize/designs': 'designs',
  '/cart': 'cart',
  '/orders': 'orders',
};

@Component({
  selector: 'cb-header-search',
  templateUrl: './header-search.html',
})
export class HeaderSearch {
  private readonly router = inject(Router);
  private readonly navigation = toSignal(this.router.events.pipe(filter((event) => event instanceof NavigationEnd)));
  private readonly params = toSignal(inject(ActivatedRoute).queryParamMap);
  private readonly destination = computed(() => {
    this.navigation();
    const path = this.router.url.split(/[?#]/)[0];
    if (path.startsWith('/orders/')) return '/orders';

    return Object.hasOwn(searchPages, path) ? path : '/accessories';
  });
  protected readonly placeholder = computed(() => 'Search ' + searchPages[this.destination()]);
  protected readonly query = computed(() => this.params()?.get('q') ?? '');

  protected search(event: SubmitEvent, value: string): void {
    event.preventDefault();
    const term = value.trim();
    void this.router.navigate([this.destination()], { queryParams: term ? { q: term } : {} });
  }
}
