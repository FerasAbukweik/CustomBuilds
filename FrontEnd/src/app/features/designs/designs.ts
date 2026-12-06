import { LoadingIndicator } from '../../shared/components/loading-indicator/loading-indicator';
import { designOptionLayers } from '../../core/utils/build-preview';
import { ControllerPreview } from '../../shared/components/controller-preview/controller-preview';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { finalize, map, tap } from 'rxjs';
import { appendPage } from '../../core/utils/append-page';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CartService } from '../../core/services/data/cart.service';
import { DesignCatalogService } from '../../core/services/data/design-catalog.service';
import { PlatformService } from '../../core/services/local/platform.service';
import { injectViewRequest } from '../../core/utils/view-request';
import type { ControllerDesignDTO } from '../../core/dtos/controllers/controller-design.dto';
import type { ControllerType } from '../../core/models/controller-type';
import { Visable } from '../../shared/directives/visable/visable';

@Component({
  selector: 'cb-designs',
  imports: [LoadingIndicator, ControllerPreview, CurrencyPipe, RouterLink, Visable],
  templateUrl: './designs.html',
  styleUrl: './designs.css',
})
export class Designs {
  protected readonly error = signal('');
  protected readonly catalog = inject(DesignCatalogService);
  protected readonly platform = inject(PlatformService);
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);
  private readonly observe = injectViewRequest();

  private readonly params = toSignal(inject(ActivatedRoute).queryParamMap);
  protected readonly search = computed(() => this.params()?.get('q')?.trim().slice(0, 100) ?? '');
  private readonly matches = signal<ControllerDesignDTO[]>([]);
  private readonly searchLoading = signal(false);
  private readonly searchHasMore = signal(false);
  protected readonly designs = computed(() => this.search() ? this.matches() : this.catalog.designs());
  protected readonly loading = computed(() => this.search() ? this.searchLoading() : this.catalog.loading());
  protected readonly hasMore = computed(() => this.search() ? this.searchHasMore() : this.catalog.hasMore());

  constructor() {
    effect((onCleanup) => {
      const platform = this.platform.controllerType();
      const search = this.search();
      this.matches.set([]);
      this.searchHasMore.set(false);
      this.searchLoading.set(false);
      const request = this.observe(
        search ? this.searchPage(platform, search, 0) : this.catalog.load(platform),
        'Could not load designs.',
        this.error,
      );
      onCleanup(() => request.unsubscribe());
    });
  }

  protected loadMore() {
    if (this.loading()) return;

    const platform = this.platform.controllerType();
    const search = this.search();
    const request = search ? this.searchPage(platform, search, this.matches().length) : this.catalog.load(platform, true);
    this.observe(request, 'Could not load designs.', this.error);
  }

  private searchPage(platform: ControllerType, search: string, taken: number) {
    this.searchLoading.set(true);
    return this.catalog.search(platform, search, taken).pipe(
      tap(({ data, totalCount }) => {
        if (platform !== this.platform.controllerType() || search !== this.search()) return;
        this.matches.update((items) => appendPage(items, data));
        this.searchHasMore.set(data.length > 0 && this.matches().length < totalCount);
      }),
      map(() => undefined),
      finalize(() => {
        if (platform === this.platform.controllerType() && search === this.search())
          this.searchLoading.set(false);
      }),
    );
  }

  protected useDesign(id: string): void {
    void this.router.navigate(['/customize'], { queryParams: { design: id } });
  }

  protected addDesign(design: ControllerDesignDTO): void {
    if (!design.available || design.price === null) return;

    const optionIds = Object.fromEntries(design.preview.options.map(({ part, id }) => [part, id]));
    this.observe(
      this.cart.add(
        { platform: design.preview.platform, selectedPartIds: design.preview.options.map(({ id }) => id), quantity: 1 },
        { platform: design.preview.platform, optionIds, name: design.name,
          details: design.description, image: '', layers: designOptionLayers(design.preview.options), price: design.price, qty: 1 },
      ),
      'Could not add the design to your cart.',
    );
  }
}
