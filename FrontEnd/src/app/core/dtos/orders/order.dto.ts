import type { Order } from '../../models/order';
import type { FulfillmentDTO } from './fulfillment.dto';

export interface OrderDTO extends Order, FulfillmentDTO {
  placedAt: string;
  version: string;
  address: string;
}
