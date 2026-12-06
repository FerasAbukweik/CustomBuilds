import type { ControllerType } from '../../models/controller-type';
import type { DesignLayerDTO } from './design-layer.dto';

export interface ControllerPreviewDTO {
  platform: ControllerType;
  options: (DesignLayerDTO & { id: string })[];
}
