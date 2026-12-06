import type { ControllerPreviewDTO } from '../dtos/controllers/controller-preview.dto';
import type { DesignLayerDTO } from '../dtos/controllers/design-layer.dto';
import type { PreviewView } from '../models/platform.types';
import type { BuildPart } from '../models/build-part.types';
import type { PlatformData } from '../models/platform-data.types';

export function thumbstickPartIndices(parts: readonly BuildPart[]) {
  return {
    base: parts.findIndex((part) => part.name === 'Thumbstick base'),
    left: parts.findIndex((part) => part.name === 'Left thumbstick'),
    right: parts.findIndex((part) => part.name === 'Right thumbstick'),
  };
}

export function isPartAvailable(
  part: BuildPart,
  parts: readonly BuildPart[],
  selection: number[]): boolean {
  const rule = part.availableWhen;
  if (!rule) return true;

  const dependency = parts.findIndex(({ name }) => name === rule.part);

  return rule.selection === 'custom'
    ? selection[dependency] > 0
    : selection[dependency] === rule.selection;
}

export function visibleBuildParts(
  parts: BuildPart[],
  selection: number[]) {
  const { base, left, right } = thumbstickPartIndices(parts);
  return parts
    .map((part, index) => ({ part, index }))
    .filter(
      ({ part, index }) =>
        isPartAvailable(part, parts, selection) &&
        (index !== base || selection[left] > 0 || selection[right] > 0),
    );
}

export function designOptionLayers(options: ControllerPreviewDTO['options']): DesignLayerDTO[] {
  return options.map(({ part, position, frontImage, rearImage }) => ({ part, position, frontImage, rearImage }));
}

export function selectedDesignLayers(data: PlatformData, selection: number[]): DesignLayerDTO[] {
  return data.parts.map((part, index) => {
    const position = selection[index];
    const layers = part.options[position]?.layers;
    return { part: part.name, position, frontImage: layers?.top, rearImage: layers?.bottom };
  });
}

export function buildPreview(
  data: PlatformData,
  view: PreviewView,
  selection: number[],
  designLayers?: readonly DesignLayerDTO[],
) {
  const { parts, imagePreview } = data;
  const { base, left, right } = thumbstickPartIndices(parts);
  const byPart = designLayers && new Map(designLayers.map((layer) => [layer.part, layer]));
  if (byPart) selection = parts.map((part) => byPart.get(part.name)?.position ?? 0);

  const customLeft = selection[left] > 0;
  const customRight = selection[right] > 0;
  const layers = imagePreview.order[view].flatMap((index) => {
    const part = parts[index];
    if (!part.availableWhen?.keepDefaultLayer && !isPartAvailable(part, parts, selection))
      return [];

    const saved = byPart?.get(part.name);
    const src = saved
      ? (view === 'top' ? saved.frontImage : saved.rearImage)
      : part.options[selection[index]]?.layers?.[view];
    if (!src) return [];

    // DualSense stick layers can contain pixels on both sides of the canvas.
    let clip: string | undefined;
    if (view === 'top' && base >= 0) {
      if (index === base && !customLeft && !customRight) return [];
      if (index === left || (index === base && !customRight)) clip = 'inset(0 50% 0 0)';
      if (index === right || (index === base && !customLeft)) clip = 'inset(0 0 0 50%)';
    }

    return [{ key: index + ':' + src, src, clip }];
  });
  const baseImage = imagePreview.base?.[view];
  if (baseImage) layers.unshift({ key: 'base:' + baseImage, src: baseImage, clip: undefined });

  return {
    ratio: imagePreview.ratio[view],
    label: imagePreview.viewNames[view] + ' of your ' + imagePreview.model,
    layers,
  };
}
