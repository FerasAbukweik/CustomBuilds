import type { ControllerPreviewDTO } from '../../../core/dtos/controllers/controller-preview.dto';
import type { DesignLayerDTO } from '../../../core/dtos/controllers/design-layer.dto';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { buildPreview, designOptionLayers } from '../../../core/utils/build-preview';
import { controllersByType } from '../../../core/data/controller-platforms';
import { ControllerType } from '../../../core/models/controller-type';
import type { PreviewView } from '../../../core/models/platform.types';
import { ControllerPartsService } from '../../../core/services/data/controller-parts.service';

@Component({
  selector: 'cb-controller-preview',
  templateUrl: './controller-preview.html',
  styleUrl: './controller-preview.css',
  host: {
    role: 'img',
    '[style.aspect-ratio]': 'displayedPreview()?.ratio ?? requestedPreview().ratio',
    '[attr.aria-label]': 'displayedPreview()?.label ?? requestedPreview().label',
    '[attr.aria-busy]': '!ready()',
    '[class.studio-shadow]': "shadow() === 'studio'",
    '[class.soft-shadow]': "shadow() === 'soft'",
  },
})
export class ControllerPreview {
  readonly controllerType = input.required<ControllerType>();
  readonly selection = input<number[]>([]);
  readonly designOptions = input<ControllerPreviewDTO['options']>();
  readonly layers = input<readonly DesignLayerDTO[]>();
  readonly view = input<PreviewView>('top');
  readonly shadow = input<'studio' | 'soft' | 'none'>('none');

  private readonly inventory = inject(ControllerPartsService);
  private readonly catalog = computed(() => controllersByType[this.controllerType()]);
  private readonly data = computed(() => this.inventory.configuredPlatform(this.catalog()));
  protected readonly rearShell = computed(() =>
    this.controllerType() === ControllerType.PS5
      ? this.catalog().imagePreview.base?.bottom
      : undefined,
  );
  protected readonly requestedPreview = computed(() => {
    const options = this.designOptions();
    const layers = options ? designOptionLayers(options) : this.layers();
    return buildPreview(layers ? this.catalog() : this.data(), this.view(), this.selection(), layers);
  });
  protected readonly displayedPreview = signal<ReturnType<typeof buildPreview> | null>(null);
  readonly ready = computed(() => this.displayedPreview() !== null);
  private readonly decodedImages = new Map<string, Promise<boolean>>();

  constructor() {
    effect((onCleanup) => {
      const scene = this.requestedPreview();
      let current = true;
      onCleanup(() => {
        current = false;
      });
      // Keep the current composite visible until the next set of layers is ready.
      void Promise.all(scene.layers.map(({ src }) => this.decodeImage(src))).then((ready) => {
        if (current) {
          this.displayedPreview.set({ ...scene, layers: scene.layers.filter((_, i) => ready[i]) });
        }
      });
    });
  }

  private decodeImage(src: string): Promise<boolean> {
    const cached = this.decodedImages.get(src);
    if (cached) return cached;

    const image = new Image();
    image.src = src;
    const result = image.decode().then(
      () => true,
      () => {
        this.decodedImages.delete(src);
        return false;
      },
    );
    this.decodedImages.set(src, result);

    return result;
  }
}
