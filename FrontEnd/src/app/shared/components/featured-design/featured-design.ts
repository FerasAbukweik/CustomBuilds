import { ControllerPreview } from '../controller-preview/controller-preview';
import { Component, computed, effect, inject } from '@angular/core';
import { injectViewRequest } from '../../../core/utils/view-request';
import { PlatformService } from '../../../core/services/local/platform.service';
import { RouterLink } from '@angular/router';
import { DesignCatalogService } from '../../../core/services/data/design-catalog.service';

@Component({
  selector: 'cb-featured-design',
  imports: [ControllerPreview, RouterLink],
  templateUrl: './featured-design.html',
})
export class FeaturedDesign {
  private readonly catalog = inject(DesignCatalogService);
  protected readonly design = computed(() => this.catalog.designs()[0]);

  constructor() {
    const observe = injectViewRequest();
    const platform = inject(PlatformService);
    effect((onCleanup) => {
      const request = observe(this.catalog.featured(platform.controllerType()), 'Could not load the featured design.');
      onCleanup(() => request.unsubscribe());
    });
  }
}
