import type { Line } from '../models/line';
import { visibleBuildParts } from './build-preview';
import { playstationData } from '../data/playstation.data';
import { xboxData } from '../data/xbox.data';

export function controllerLineDetails(line: Line): string {
  if (line.layers || line.configuration || line.id || !line.details.includes(' · ')) return line.details;

  const data = [playstationData, xboxData].find(({ id, imagePreview }) =>
    line.platform ? id === line.platform : imagePreview.model === line.name,
  );
  if (!data) return line.details;

  const names = line.details.split(' · ');
  const saved = line.selection;
  if (saved?.length === data.parts.length) {
    const parts = visibleBuildParts(data.parts, saved);
    if (parts.length === names.length)
      return names.filter((_, index) => saved[parts[index].index] !== 0).join(' · ');

    return line.details;
  }

  return line.details;
}
