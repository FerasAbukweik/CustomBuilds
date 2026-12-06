import type { Accessory } from '../../models/accessory.types';
import type { AccessoryDTO } from './accessory.dto';

export type AccessoryInput = Pick<
  Accessory,
  'name' | 'category' | 'price' | 'image' | 'description'
> & Pick<AccessoryDTO, 'platform'>;
