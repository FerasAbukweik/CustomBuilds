import type { ControllerType } from '../../models/controller-type';

export interface ControllerPriceDTO {
  id: string;
  platform: ControllerType;
  basePrice: number;
  version: string;
}
