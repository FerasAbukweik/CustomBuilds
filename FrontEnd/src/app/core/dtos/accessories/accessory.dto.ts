import type { ControllerType } from '../../models/controller-type';
import type { Accessory } from '../../models/accessory.types';

export interface AccessoryDTO extends Accessory {
  platform: ControllerType;
  enabled: boolean;
  inCartQty: number;
  version: string;
}
