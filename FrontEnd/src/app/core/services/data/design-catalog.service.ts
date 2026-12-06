import { PageReadCache } from '../local/page-read-cache';
import { PlatformService } from '../local/platform.service';
import { defer, finalize, map, of, type Observable } from 'rxjs';
import { CatalogList, saveCatalogChange } from '../../utils/catalog-list';
import { DesignsApiService, type PublishDesign } from '../api/designs-api.service';
import { Injectable, computed, inject, signal } from '@angular/core';
import type { ControllerDesignDTO } from '../../dtos/controllers/controller-design.dto';
import { ControllerType } from '../../models/controller-type';

@Injectable({ providedIn: 'root' })
export class DesignCatalogService {
  private readonly cache = inject(PageReadCache);
  private readonly api = inject(DesignsApiService);
  private readonly publicCatalog = {
    [ControllerType.PS5]: new CatalogList<ControllerDesignDTO>(),
    [ControllerType.Xbox]: new CatalogList<ControllerDesignDTO>(),
  };
  private readonly adminCatalog = {
    [ControllerType.PS5]: new CatalogList<ControllerDesignDTO>(),
    [ControllerType.Xbox]: new CatalogList<ControllerDesignDTO>(),
  };

  private readonly platform = inject(PlatformService);
  private readonly adminPlatform = signal<ControllerType>(ControllerType.PS5);
  readonly designs = computed(() =>
    this.publicCatalog[this.platform.data().id].rows().filter((row) => row.published)
      .sort((left, right) => Number(right.selected) - Number(left.selected)),
  );
  readonly adminDesigns = computed(() => this.adminCatalog[this.adminPlatform()].rows());

  private readonly publicPages = signal<Partial<Record<ControllerType, {
    generation: symbol;
    fullPage: boolean;
    taken: number;
    hasMore: boolean;
    loading: boolean;
  }>>>({});
  readonly hasMore = computed(() => this.publicPages()[this.platform.controllerType()]?.hasMore ?? true);
  readonly loading = computed(() => this.publicPages()[this.platform.controllerType()]?.loading ?? false);
  readonly adminHasMore = signal(true);
  readonly adminLoading = signal(false);

  load(platform = this.platform.controllerType(), append = false) {
    return this.loadPublicPage(platform, 12, append);
  }

  search(platform: ControllerType, search: string, taken: number) {
    return this.api.list(platform, { taken, sectionSize: 12 }, false, search);
  }

  findLoaded(platform: ControllerType, id: string) {
    if (this.publicPages()[platform]?.generation !== this.cache.generation('designs')) return undefined;

    return this.publicCatalog[platform].rows().find((row) => row.id === id && row.published);
  }

  get(id: string) {
    return this.api.get(id);
  }

  featured(platform = this.platform.controllerType()) {
    return this.loadPublicPage(platform, 1);
  }

  private loadPublicPage(platform: ControllerType, sectionSize: number, append = false) {
    return defer(() => {
      const generation = this.cache.generation('designs');
      const saved = this.publicPages()[platform];
      const page = saved?.generation === generation ? saved : {
        generation, taken: 0, fullPage: false, hasMore: true, loading: false,
      };
      if (page.loading || !page.hasMore || (!append && (page.fullPage || (sectionSize === 1 && page.taken > 0)))) {
        return of(undefined);
      }

      this.publicPages.update((pages) => ({ ...pages, [platform]: { ...page, loading: true } }));
      const request = this.api.list(platform, { taken: page.taken, sectionSize }).pipe(
        map(({ data, totalCount }) => {
          const taken = page.taken + data.length;
          this.publicPages.update((pages) => ({
            ...pages, [platform]: { generation, fullPage: sectionSize > 1, taken, hasMore: data.length > 0 && taken < totalCount, loading: true },
          }));
          return data;
        }),
      );

      return this.publicCatalog[platform].load(request, page.taken > 0).pipe(
        finalize(() => this.publicPages.update((pages) => {
          const current = pages[platform] ?? page;
          return { ...pages, [platform]: { ...current, loading: false } };
        })),
      );
    });
  }

  publish(
    input: Omit<PublishDesign, 'optionIds'>,
    options: ControllerDesignDTO['preview']['options'],
  ) {
    const draft: ControllerDesignDTO = {
      id: 'draft-' + crypto.randomUUID(),
      version: '',
      name: input.name,
      description: input.description,
      preview: { platform: input.platform, options },
      price: null,
      available: false,
      published: true,
      selected: false,
    };
    return this.change(draft, this.api.publish({ ...input, optionIds: options.map(({ id }) => id) }));
  }

  private change(draft: ControllerDesignDTO, request: Observable<ControllerDesignDTO>) {
    return saveCatalogChange(
      draft,
      request,
      this.publicCatalog[draft.preview.platform],
      this.adminCatalog[draft.preview.platform],
    );
  }

  listAdmin(platform: ControllerType, append = false) {
    return defer(() => {
      this.adminPlatform.set(platform);
      if (append && (this.adminLoading() || !this.adminHasMore())) return of(undefined);

      const catalog = this.adminCatalog[platform];
      const taken = append ? catalog.rows().length : 0;
      this.adminLoading.set(true);
      const request = this.api.list(platform, { taken, sectionSize: 12 }, true).pipe(
        map(({ data, totalCount }) => {
          this.adminHasMore.set(data.length > 0 && taken + data.length < totalCount);
          return data;
        }),
      );
      return catalog.load(request, append).pipe(finalize(() => this.adminLoading.set(false)));
    });
  }

  save(design: ControllerDesignDTO) {
    const { name, description } = design;
    const draft = { ...design, name: name.trim(), description: description.trim() };
    return this.change(draft, this.api.save(draft).pipe(map((version) => ({ ...draft, version }))));
  }
}
