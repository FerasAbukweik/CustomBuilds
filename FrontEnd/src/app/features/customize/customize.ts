import { forkJoin, of, switchMap } from 'rxjs';
import { Component, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { FinishPicker } from './components/finish-picker/finish-picker';
import { PublishDesignDialog } from './components/publish-design-dialog/publish-design-dialog';
import { injectViewRequest } from '../../core/utils/view-request';
import { AuthService } from '../../core/services/data/auth.service';
import { ControllerPreview } from '../../shared/components/controller-preview/controller-preview';
import { CurrencyPipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  isPartAvailable,
  thumbstickPartIndices,
  visibleBuildParts,
} from '../../core/utils/build-preview';
import { PlatformService } from '../../core/services/local/platform.service';
import { ControllerPartsService } from '../../core/services/data/controller-parts.service';
import { DesignCatalogService } from '../../core/services/data/design-catalog.service';
import { ControllerBuilderService } from '../../core/services/data/controller-builder.service';
import type { PartOptionDTO } from '../../core/dtos/controllers/part-option.dto';
import { partIcon } from './part-icons';

import { FeaturedDesign } from '../../shared/components/featured-design/featured-design';

@Component({
  selector: 'cb-customize',
  imports: [
    FinishPicker,
    PublishDesignDialog,
    RouterLink,
    CurrencyPipe,
    FeaturedDesign,
    ControllerPreview,
  ],
  templateUrl: './customize.html',
  styleUrl: './customize.css',
})
export class Customize {
  private readonly observe = injectViewRequest();
  private readonly platform = inject(PlatformService);
  private readonly inventory = inject(ControllerPartsService);
  private readonly designs = inject(DesignCatalogService);
  private readonly builder = inject(ControllerBuilderService);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);
  protected readonly controllerPreview = viewChild(ControllerPreview);
  protected readonly data = this.builder.data;
  protected readonly inventoryError = signal('');
  protected readonly available = computed(() => this.builder.available(this.selection()));

  private readonly draft = signal<number[] | null>(null);
  private readonly pricedDesign = signal<{ selection: number[]; price: number } | null>(null);
  protected readonly stage = signal(0);
  protected readonly rear = signal(false);
  protected readonly added = signal(false);
  protected readonly selection = computed(() => this.draft() ?? this.savedSelection());
  private readonly thumbstickParts = computed(() => thumbstickPartIndices(this.data().parts));
  protected readonly visibleParts = computed(() => {
    const data = this.data();
    const inventory = this.inventory.inventory();
    return visibleBuildParts(data.parts, this.selection())
      .filter(({ part }) => inventory[data.id + ':' + part.name])
      .sort(
        (left, right) =>
          inventory[data.id + ':' + left.part.name].displayOrder -
          inventory[data.id + ':' + right.part.name].displayOrder,
      );
  });
  protected readonly customizations = computed(() =>
    this.visibleParts().filter(
      ({ part, index }) => this.selection()[index] !== 0 && part.options[this.selection()[index]],
    ),
  );
  private readonly selectedOptions = computed(() =>
    this.data().parts.map((part, i) => part.options[this.selection()[i]]),
  );
  protected readonly total = computed(() => {
    const selection = this.selection();
    const design = this.pricedDesign();
    return design?.selection === selection ? design.price : this.builder.price(selection);
  });
  protected readonly previewView = computed(() => (this.rear() ? 'bottom' : 'top'));
  protected readonly currentPart = computed(() => this.data().parts[this.stage()]);
  protected readonly currentOption = computed(() => this.selectedOptions()[this.stage()]);
  constructor() {
    effect((onCleanup) => {
      const platform = this.platform.data();
      const designId = this.query()?.get('design') ?? undefined;
      const saved = this.readDraft(platform.storage.draft);
      const cachedDesign = designId
        ? untracked(() => this.designs.findLoaded(platform.id, designId))
        : undefined;
      this.draft.set(null);
      this.pricedDesign.set(null);
      this.stage.set(0);
      this.rear.set(false);
      this.added.set(false);
      const design = designId && !cachedDesign
        ? this.designs.get(designId)
        : of(cachedDesign);

      const sub = this.observe(
        design.pipe(
          switchMap((selectedDesign) => {
            const matchingDesign = selectedDesign?.preview.platform === platform.id ? selectedDesign : undefined;
            const designOptions = matchingDesign?.preview.options;
            const savedOptions = this.readSavedOptions(platform.storage.draft);
            const legacyPositions = designOptions ? [] : platform.parts.flatMap((part, index) => {
              const position = saved[index];
              const key = platform.id + ':' + part.name;
              return Number.isInteger(position) && position > 0 && savedOptions[key]?.position !== position
                ? [key + '/' + position]
                : [];
            });

            return forkJoin({
              studio: this.inventory.loadStudio(platform.id, legacyPositions, savedOptions, matchingDesign),
              matchingDesign: of(matchingDesign),
              legacyPositions: of(legacyPositions),
            });
          }),
        ),
        'Could not load controller parts or the selected design.',
        this.inventoryError,
        ({ matchingDesign, legacyPositions }) => {
          if (!matchingDesign) {
            if (legacyPositions.length) this.builder.saveDraft(this.savedSelection());
            return;
          }

          const inventory = this.inventory.inventory();
          const defaults = this.builder.defaultSelection();
          const optionIds = new Map(matchingDesign.preview.options.map(({ part, id }) => [part, id]));
          const selection = this.clearUnavailableParts(platform.parts.map(({ name }, index) =>
            inventory[platform.id + ':' + name]?.options.find(({ id }) => id === optionIds.get(name))
              ?.position ?? defaults[index],
          ));
          const selectedIds = this.builder.optionIds(selection);
          if (matchingDesign.price !== null && selectedIds && Object.keys(selectedIds).length === optionIds.size
            && Object.entries(selectedIds).every(([part, id]) => optionIds.get(part) === id)) {
            this.pricedDesign.set({ selection, price: matchingDesign.price });
          }
          this.save(selection);
        },
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly publishForm = signal(false);

  protected readonly partIcon = partIcon;

  protected select(index: number): void {
    const previous = this.selection();
    const selection = previous.map((value, i) => (i === this.stage() ? index : value));
    const { base, left, right } = this.thumbstickParts();
    if (base >= 0) {
      if (!selection[left] && !selection[right]) {
        selection[base] = 0;
      } else if (!previous[left] && !previous[right]) {
        selection[base] = 1;
      }
    }

    this.save(this.clearUnavailableParts(selection));
    this.setPartView(this.stage());
  }

  protected step(index: number): void {
    this.stage.set(index);
    this.setPartView(index);
  }

  protected reset(): void {
    this.save(this.builder.defaultSelection());
    this.step(0);
  }

  protected add(): void {
    this.observe(
      this.builder.addToCart(this.selection(), this.total()),
      'Could not add the controller to your cart.',
      undefined,
      (saved) => this.added.set(saved),
    );
  }

  private setPartView(index: number): void {
    const part = this.data().parts[index];
    this.rear.set((part.previewView ?? (part.name === 'Triggers' ? 'bottom' : 'top')) === 'bottom');
  }

  private save(selection: number[]): void {
    this.draft.set(selection);
    this.added.set(false);
    this.builder.saveDraft(selection);
  }

  private clearUnavailableParts(selection: number[]): number[] {
    return this.data().parts.map((part, index) =>
      isPartAvailable(part, this.data().parts, selection) ? selection[index] : 0,
    );
  }

  private readSavedOptions(key: string): Record<string, PartOptionDTO> {
    try {
      const saved = JSON.parse(localStorage.getItem(key + ':options') ?? '{}');
      return saved && typeof saved === 'object' && !Array.isArray(saved) ? saved : {};
    } catch {
      return {};
    }
  }

  private readDraft(key: string): number[] {
    try {
      const saved: unknown = JSON.parse(localStorage.getItem(key) ?? 'null');
      return Array.isArray(saved) ? saved : [];
    } catch {
      return [];
    }
  }

  private savedSelection(): number[] {
    const data = this.data();
    const saved = this.readDraft(data.storage.draft);
    const inventory = this.inventory.inventory();

    const selection = data.parts.map((part, i) => {
      const index = saved[i];
      const options = inventory[data.id + ':' + part.name]?.options;
      return Number.isInteger(index) &&
        index >= 0 &&
        (options?.some((option) => option.position === index) ?? index < part.options.length)
        ? index
        : this.builder.defaultSelection()[i];
    });
    const { base, left, right } = this.thumbstickParts();
    if (base >= 0 && !selection[left] && !selection[right]) selection[base] = 0;

    return this.clearUnavailableParts(selection);
  }
}
