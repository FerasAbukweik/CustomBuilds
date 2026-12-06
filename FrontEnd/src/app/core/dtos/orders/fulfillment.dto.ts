import { OrderStatus } from '../../models/order-status';
export interface FulfillmentDTO {
  stage: OrderStatus;
  carrier?: string;
  trackingNumber?: string;
}
