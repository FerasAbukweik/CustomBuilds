import type { ControllerPreviewDTO } from '../../dtos/controllers/controller-preview.dto';
import { of } from 'rxjs';
import { computed, inject, Injectable } from '@angular/core';
import { selectedDesignLayers, visibleBuildParts } from '../../utils/build-preview';
import { PlatformService } from '../local/platform.service';
import { CartService } from './cart.service';
import { ControllerPartsService } from './controller-parts.service';

@Injectable({ providedIn: 'root' })
export class ControllerBuilderService {
  private readonly platform = inject(PlatformService);
  private readonly inventory = inject(ControllerPartsService);
  private readonly store = inject(CartService);

  readonly data = computed(() => this.inventory.configuredPlatform(this.platform.data()));

  readonly defaultSelection = computed(() => {
    const platform = this.platform.data();
    const inventory = this.inventory.inventory();

    return platform.parts.map((part) => {
      const row = inventory[platform.id + ':' + part.name];
      if (!row) return part.defaultOption ?? 0;

      return (
        row.options.find((option) =>
          row.defaultOptionId != null
            ? option.id === row.defaultOptionId
            : option.position === (part.defaultOption ?? 0),
        )?.position ?? 0
      );
    });
  });

  optionAvailable(part: number, option: number): boolean {
    const platform = this.platform.data();
    const row = this.inventory.inventory()[platform.id + ':' + platform.parts[part].name];
    const item = row?.options.find((item) => item.position === option);

    return !!item?.visible && item.stock > 0;
  }

  available(selection: number[]): boolean {
    return (
      this.inventory.ready() &&
      visibleBuildParts(this.data().parts, selection).every(({ index }) =>
        this.optionAvailable(index, selection[index]),
      )
    );
  }

  price(selection: number[]): number | null {
    const data = this.data();
    if (data.basePrice === undefined) return null;

    let cents = Math.round(data.basePrice * 100);
    for (const [index, part] of data.parts.entries()) {
      const option = part.options[selection[index]];
      if (!option) return null;

      cents += Math.round(option.price * 100);
    }
    return cents / 100;
  }

  saveDraft(selection: number[]): void {
    const data = this.data();
    const inventory = this.inventory.inventory();
    const options = Object.fromEntries(data.parts.flatMap((part, index) => {
      const key = data.id + ':' + part.name;
      const option = inventory[key]?.options.find((row) => row.position === selection[index]);
      return option ? [[key, option]] : [];
    }));

    try {
      localStorage.setItem(data.storage.draft, JSON.stringify(selection));
      localStorage.setItem(data.storage.draft + ':options', JSON.stringify(options));
    } catch {
      // The active draft remains usable when browser storage is unavailable.
    }
  }

  optionIds(selection: number[]): Record<string, string> | null {
    const options = this.designOptions(selection);
    return options && Object.fromEntries(options.map(({ part, id }) => [part, id]));
  }

  designOptions(selection: number[]): ControllerPreviewDTO['options'] | null {
    const platform = this.data();
    const inventory = this.inventory.inventory();
    const selected: ControllerPreviewDTO['options'] = [];
    for (const [index, part] of platform.parts.entries()) {
      const option = inventory[platform.id + ':' + part.name]?.options.find(
        (item) => item.position === selection[index],
      );
      if (!option) return null;

      const { id, position, frontImage, rearImage } = option;
      selected.push({ part: part.name, id, position, frontImage, rearImage });
    }

    return selected;
  }

  addToCart(selection: number[], price: number | null) {
    if (!this.available(selection)) return of(false);

    const data = this.data();
    const optionIds = this.optionIds(selection);
    if (!optionIds || data.basePrice === undefined || price === null) return of(false);

    return this.store.add(
      {
        platform: data.id,
        selectedPartIds: Object.values(optionIds),
        quantity: 1,
      },
      {
        platform: data.id,
        optionIds,
        selection,
        layers: selectedDesignLayers(data, selection),
        name: data.name,
        details: visibleBuildParts(data.parts, selection)
          .filter(({ index }) => selection[index] !== 0)
          .map(({ part, index }) => part.options[selection[index]].name)
          .join(' · '),
        configuration: {
          controllerType: data.id,
          basePrice: data.basePrice,
          options: visibleBuildParts(data.parts, selection).map(({ part, index }) => {
            const option = part.options[selection[index]];
            return {
              part: part.name,
              optionId: optionIds[part.name],
              name: option.name,
              price: option.price,
            };
          }),
        },
        image: data.imagePreview.thumbnail,
        price,
        qty: 1,
      },
    );
  }
}
