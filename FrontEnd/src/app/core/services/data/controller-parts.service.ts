import { PageReadCache } from '../local/page-read-cache';
import type { ControllerDesignDTO } from '../../dtos/controllers/controller-design.dto';
import { rollbackOnFailure } from '../../utils/rollback-on-failure';
import { defer, finalize, forkJoin, map, of, switchMap, tap } from 'rxjs';
import { Injectable, inject, signal } from '@angular/core';
import { PartInventoryDTO } from '../../dtos/controllers/part-inventory.dto';
import type { ControllerPriceDTO } from '../../dtos/controllers/controller-price.dto';
import type { PartInputDTO } from '../../dtos/controllers/part-input.dto';
import type { ControllerType } from '../../models/controller-type';
import type { PartOptionDTO } from '../../dtos/controllers/part-option.dto';
import type { PlatformData } from '../../models/platform-data.types';

import { ControllerPartsApiService } from '../api/controller-parts-api.service';

const optionsSectionSize = 24;
const wideOptionsSectionSize = 36;

@Injectable({ providedIn: 'root' })
export class ControllerPartsService {
  private readonly cache = inject(PageReadCache);
  private readonly loadedPlatforms = new Map<ControllerType, symbol>();
  private readonly api = inject(ControllerPartsApiService);
  private readonly state = signal<Record<string, PartInventoryDTO>>({});
  private readonly priceState = signal<Partial<Record<ControllerType, ControllerPriceDTO>>>({});
  readonly prices = this.priceState.asReadonly();
  readonly inventory = this.state.asReadonly();
  readonly ready = signal(false);
  readonly loading = signal(false);

  readonly studioPlatform = signal<ControllerType | null>(null);
  readonly optionPages = signal<
    Partial<Record<string, { optionIds: string[]; remaining: number; loading: boolean }>>
  >({});
  private requestVersion = 0;

  configuredPlatform(platform: PlatformData): PlatformData {
    const inventory = this.inventory();
    return {
      ...platform,
      basePrice: this.prices()[platform.id]?.basePrice ?? platform.basePrice,
      parts: platform.parts.map((part) => {
        const row = inventory[platform.id + ':' + part.name];
        if (!row) return part;

        const options = [...part.options];
        for (const option of row.options) {
          options[option.position] = {
            layers: {
              top: option.frontImage ?? undefined,
              bottom: option.rearImage ?? undefined,
            },
            name: option.name,
            price: option.price,
            color: option.color,
            thumbnail: option.thumbnail || undefined,
          };
        }

        return { ...part, options };
      }),
    };
  }

  fetchParts(platform: ControllerType, legacyPositions: readonly string[] = []) {
    return this.api.studio(platform).pipe(
      switchMap((parts) => this.restorePositions(parts, legacyPositions)),
    );
  }

  private restorePositions(parts: PartInventoryDTO[], positions: readonly string[]) {
    if (!positions.length) return of(parts);

    const requests = [...new Set(positions)].flatMap((reference) => {
      const separator = reference.lastIndexOf('/');
      const part = parts.find(({ key }) => key === reference.slice(0, separator));
      const position = Number(reference.slice(separator + 1));
      if (!part || !Number.isInteger(position) || position <= 0
        || part.options.some((option) => option.position === position)) return [];

      return [this.api.options(part.id, { taken: 0, sectionSize: 1 }, position).pipe(
        map(({ data }) => ({ key: part.key, options: data })),
      )];
    });

    return requests.length ? forkJoin(requests).pipe(
      map((pages) => parts.map((part) => ({
        ...part,
        options: [...part.options, ...pages.filter(({ key }) => key === part.key).flatMap(({ options }) => options)],
      }))),
    ) : of(parts);
  }

  loadStudio(
    platform: ControllerType,
    legacyPositions: readonly string[] = [],
    savedOptions: Record<string, PartOptionDTO> = {},
    design?: Pick<ControllerDesignDTO, 'id' | 'preview'>,
  ) {
    return defer(() => {
      const version = ++this.requestVersion;
      this.loading.set(true);
      this.ready.set(false);

      this.studioPlatform.set(null);
      const generation = this.cache.generation('parts');
      const prefix = platform + ':';
      const reusable = this.loadedPlatforms.get(platform) === generation;
      if (!reusable) {
        this.optionPages.update((pages) => Object.fromEntries(
          Object.entries(pages).filter(([key]) => !key.startsWith(prefix)),
        ));
      }

      const parts = reusable
        ? this.restorePositions(Object.values(this.inventory()).filter(({ key }) => key.startsWith(prefix)), legacyPositions)
        : this.fetchParts(platform, legacyPositions);

      const selectedIds = new Map(design?.preview.options.map(({ part, id }) => [platform + ':' + part, id]));

      return forkJoin({ parts, price: this.api.price(platform) }).pipe(
        switchMap(({ parts, price }) => {
          const missing = parts.some(({ key, options }) => {
            const id = selectedIds.get(key);
            return id !== undefined && !options.some((option) => option.id === id)
              && !(savedOptions[key]?.id === id && savedOptions[key]?.visible);
          });
          const request = design && missing ? this.api.selectedOptions(design.id) : of([]);
          return request.pipe(map((options) => ({ parts, price, options })));
        }),
        tap(({ parts, price, options }) => {
          if (version !== this.requestVersion) return;

          const downloaded = new Map(options.map((option) => [option.id, option]));
          this.state.update((current) => ({
            ...Object.fromEntries(
              Object.entries(current).filter(([key]) => !key.startsWith(platform + ':')),
            ),
            ...Object.fromEntries(parts.map((part) => {
              const saved = savedOptions[part.key];
              const selected = selectedIds.get(part.key);
              const option = design
                ? (selected === undefined ? undefined : downloaded.get(selected))
                  ?? (saved?.id === selected && saved?.visible ? saved : undefined)
                : saved;
              return [part.key, option && !part.options.some((row) => row.position === option.position)
                ? { ...part, options: [...part.options, option] }
                : part];
            })),
          }));
          this.priceState.update((current) => ({ ...current, [platform]: price }));
          this.loadedPlatforms.set(platform, generation);
          this.studioPlatform.set(platform);
          this.ready.set(true);
        }),
        finalize(() => {
          if (version === this.requestVersion) this.loading.set(false);
        }),
      );
    });
  }

  loadOptions(key: string) {
    return defer(() => {
      const version = this.requestVersion;
      const partId = this.inventory()[key]?.id;
      if (!partId) return of(undefined);

      const previous = this.optionPages()[key];
      if (previous?.loading || previous?.remaining === 0)
        return of(undefined);

      // The studio preview can contain selected options from later pages.
      const optionIds = previous?.optionIds ?? [];
      const remaining = previous?.remaining ?? 0;
      const pending = { optionIds, remaining, loading: true };
      this.optionPages.update((pages) => ({ ...pages, [key]: pending }));

      const sectionSize = matchMedia('(min-width: 1280px)').matches
        ? wideOptionsSectionSize
        : optionsSectionSize;

      return this.api
        .options(partId, { taken: optionIds.length, sectionSize })
        .pipe(
          tap((page) => {
            if (version !== this.requestVersion) return;

            this.state.update((current) => {
              const part = current[key];
              if (!part) return current;

              const options = new Map(part.options.map((option) => [option.id, option]));
              for (const option of page.data) options.set(option.id, option);

              return {
                ...current,
                [key]: {
                  ...part,
                  options: [...options.values()].sort(
                    (left, right) => left.position - right.position,
                  ),
                },
              };
            });
            const loadedIds = [...new Set([...optionIds, ...page.data.map((option) => option.id)])];
            this.optionPages.update((pages) => ({
              ...pages,
              [key]: {
                optionIds: loadedIds,
                remaining: loadedIds.length > optionIds.length ? Math.max(0, page.totalCount - loadedIds.length) : 0,
                loading: false,
              },
            }));
          }),
          finalize(() => {
            if (this.optionPages()[key] === pending)
              this.optionPages.update((pages) => ({ ...pages, [key]: previous }));
          }),
        );
    });
  }

  createPart(controllerId: string, name: string, side: PartInventoryDTO['side'], displayOrder: number) {
    return this.api.createPart(controllerId, name, side, displayOrder).pipe(
      tap((part) => this.state.update((current) => ({ ...current, [part.key]: part }))),
    );
  }

  lowStock() {
    return this.api.lowStock();
  }

  savePrice(price: ControllerPriceDTO, value: number) {
    return defer(() => {
      const optimistic = { ...price, basePrice: value };
      this.priceState.update((prices) => ({ ...prices, [price.platform]: optimistic }));
      return this.api.savePrice(price, value).pipe(
        map((version) => {
          const updated = { ...optimistic, version };
          this.priceState.update((prices) =>
            prices[price.platform] === optimistic
              ? { ...prices, [price.platform]: updated }
              : prices,
          );
        }),
        rollbackOnFailure(() => {
          this.priceState.update((prices) =>
            prices[price.platform] === optimistic ? { ...prices, [price.platform]: price } : prices,
          );
        }),
      );
    });
  }

  save(inventory: PartInventoryDTO, id: string | null, option: PartInputDTO, thumbnail?: File | null) {
    return defer(() => {
      const current = this.inventory()[inventory.key] ?? inventory;
      const previous = current.options.find((row) => row.id === id);
      const draft = {
        ...(previous ?? {
          id: crypto.randomUUID(),
          position: (current.options.at(-1)?.position ?? -1) + 1,
          color: 'var(--color-swatch-default)',
        }),
        ...option,
        name: option.name.trim(),
        thumbnail: thumbnail === null ? '' : option.thumbnail,
      };
      const patch = (from: string, row?: typeof draft, version?: string) => {
        const part = this.inventory()[inventory.key];
        if (!part) return;
        const options = part.options.filter((entry) => entry.id !== from && entry.id !== row?.id);
        if (row) options.push(row);
        this.state.update((sets) => ({
          ...sets,
          [part.key]: {
            ...part,
            version: version ?? part.version,
            options: options.sort((a, b) => a.position - b.position),
          },
        }));
      };
      patch(draft.id, draft);
      return this.api.save(inventory, id, option, thumbnail).pipe(
        map((saved) => {
          patch(draft.id, { ...draft, id: saved.id, position: saved.position, thumbnail: saved.thumbnail }, saved.version);
          return this.inventory()[inventory.key];
        }),
        rollbackOnFailure(() => {
          if (this.inventory()[inventory.key]?.options.includes(draft)) patch(draft.id, previous);
        }),
      );
    });
  }
}
