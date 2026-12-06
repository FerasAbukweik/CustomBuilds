import type { PreviewView } from './platform.types';

export interface BuildOption {
  name: string;
  color: string;
  price: number;
  thumbnail?: string;
  layers?: Partial<Record<PreviewView, string>>;
}
