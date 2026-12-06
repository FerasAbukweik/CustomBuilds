import type { PartOptionDTO } from './part-option.dto';

export interface PartInventoryDTO {
  id: string;
  key: string;
  version: string;
  options: PartOptionDTO[];
  side: 'Front' | 'Rear';
  displayOrder: number;
  defaultOptionId?: string | null;
}
