import type { DesignLayerDTO } from '../dtos/controllers/design-layer.dto';
import type { ControllerType } from './controller-type';
import type { ControllerConfiguration } from './controller-configuration';

export interface Line {
  id?: string | null;
  platform?: ControllerType;
  selection?: number[];
  designId?: string;
  optionIds?: Record<string, string>;
  configuration?: ControllerConfiguration;
  name: string;
  details: string;
  price: number;
  qty: number;
  image: string;
  layers?: DesignLayerDTO[] | null;
}
