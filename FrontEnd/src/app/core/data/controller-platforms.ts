import { ControllerType } from '../models/controller-type';
import { playstationData } from './playstation.data';
import { xboxData } from './xbox.data';



export const controllersByType = {
  [ControllerType.PS5]: playstationData,
  [ControllerType.Xbox]: xboxData,
} satisfies Record<ControllerType, typeof playstationData>;

export const controllerPlatforms = controllersByType;
