import type { ControllerType } from './controller-type';

export interface ControllerConfiguration {
  controllerType: ControllerType;
  basePrice: number;
  options: { part: string; optionId: string; name: string; price: number }[];
}
