import type { ControllerType } from './controller-type';
import type { BuildPart } from './build-part.types';
import type { PreviewView } from './platform.types';

export interface PlatformData {
  type: ControllerType;
  id: ControllerType;
  label: string;
  family: string;
  name: string;
  description: string;
  compatibility: string;
  finish: string;
  media: {
    video: string;
    poster: string;
    editorial: string;
    front: string;
    frontHeight: number;
    rear: string;
    rearHeight: number;
    rearCredit: { author: string; source: string; license: string; licenseUrl: string };
  };
  basePrice?: number;
  parts: BuildPart[];
  imagePreview: {
    model: string;
    studio: string;
    credit: string;
    viewNames: Record<PreviewView, string>;
    ratio: Record<PreviewView, string>;
    base?: Record<PreviewView, string>;
    order: Record<PreviewView, readonly number[]>;
    thumbnail: string;
    source: string;
  };
  storage: { draft: string };
}
