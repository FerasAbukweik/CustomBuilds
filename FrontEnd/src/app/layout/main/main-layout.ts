import { Component, ViewEncapsulation, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { DesignCatalogService } from '../../core/services/data/design-catalog.service';
import { PlatformService } from '../../core/services/local/platform.service';
import { injectViewRequest } from '../../core/utils/view-request';
import { Footer } from '../../shared/components/footer/footer';
import { Header } from '../../shared/components/header/header';

@Component({
  selector: 'cb-main-layout',
  imports: [Header, Footer, RouterOutlet],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.css',
  encapsulation: ViewEncapsulation.None,
})
export class MainLayout {
  private readonly route = inject(ActivatedRoute);
  private readonly platform = inject(PlatformService);
  protected readonly catalog = inject(DesignCatalogService);
  private readonly observe = injectViewRequest();

  private readonly page = toSignal(
    inject(Router).events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.route.snapshot.firstChild),
    ),
    { initialValue: this.route.snapshot.firstChild },
  );

  protected readonly catalogError = signal('');
  protected readonly home = computed(() => this.page()?.routeConfig?.path === '');
  protected readonly hasFooter = computed(() => this.page()?.data['storefrontFooter'] === true);
  private readonly needsDesigns = computed(() => this.page()?.data['designCatalog'] === true);

  constructor() {
    const title = inject(Title);
    const meta = inject(Meta);

    effect(() => {
      const platform = this.platform.data();
      title.setTitle(`CustomBuilds | ${platform.label} Custom Controllers`);
      meta.updateTag({ name: 'description', content: platform.description });
    });

    effect((onCleanup) => {
      if (this.needsDesigns()) {
        const request = this.loadDesigns();
        onCleanup(() => request.unsubscribe());
      } else {
        this.catalogError.set('');
      }
    });
  }

  protected loadDesigns() {
    return this.observe(
      this.catalog.load(this.platform.controllerType()),
      'Could not load controller designs.',
      this.catalogError,
    );
  }
}
