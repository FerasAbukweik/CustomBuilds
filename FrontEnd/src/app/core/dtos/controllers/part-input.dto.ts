import type { PartOptionDTO } from './part-option.dto';

export type PartInputDTO = Pick<
  PartOptionDTO,
  'name' | 'price' | 'stock' | 'visible' | 'thumbnail'
>;
