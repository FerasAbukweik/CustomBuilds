import type { ControllerType } from '../../models/controller-type';

export interface AddCartItemDTO {
  platform?: ControllerType;
  selectedPartIds?: string[];
  accessoryId?: string;
  quantity: number;
}
