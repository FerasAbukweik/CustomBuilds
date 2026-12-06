import type { DesignLayerDTO } from '../controllers/design-layer.dto';
import type { ControllerType } from '../../models/controller-type';

export interface OrderLineDTO {
  controllerType?: ControllerType | null;
  name: string;
  details: string;
  itemPrice: number;
  qty: number;
  total: number;
  image: string;
  layers?: DesignLayerDTO[] | null;
}
