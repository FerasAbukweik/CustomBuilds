export enum ControllerType {
  PS5 = 1,
  Xbox = 2,
}

export const controllerLabels: Record<ControllerType, string> = {
  [ControllerType.PS5]: 'PlayStation',
  [ControllerType.Xbox]: 'Xbox',
};
