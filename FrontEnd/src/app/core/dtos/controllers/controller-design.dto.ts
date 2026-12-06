import type { ControllerPreviewDTO } from './controller-preview.dto';

export interface ControllerDesignDTO {
  id: string;
  name: string;
  description: string;
  published: boolean;
  selected: boolean;
  preview: ControllerPreviewDTO;
  price: number | null;
  available: boolean;
  version: string;
}
