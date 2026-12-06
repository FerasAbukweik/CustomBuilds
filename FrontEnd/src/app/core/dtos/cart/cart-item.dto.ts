import type { Line } from '../../models/line';

export interface CartItemDTO extends Line {
  key: string;
  enabled: boolean;
}
