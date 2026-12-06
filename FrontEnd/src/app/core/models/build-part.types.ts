import type { BuildOption } from './build-option.types';
import type { PreviewView } from './platform.types';

export interface BuildPart {
  name: string;
  options: BuildOption[];
  defaultOption?: number;
  previewView?: PreviewView;
  availableWhen?: {
    part: string;
    selection: number | 'custom';
    keepDefaultLayer?: boolean;
  };
}
