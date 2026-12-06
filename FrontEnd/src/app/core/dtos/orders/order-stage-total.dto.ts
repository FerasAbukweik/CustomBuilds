import { OrderStatus } from '../../models/order-status';
export interface OrderStageTotalDTO {
  stage: OrderStatus;
  count: number;
  total: number;
}
