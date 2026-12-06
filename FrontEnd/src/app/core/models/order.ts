import type { OrderLineDTO } from '../dtos/orders/order-line.dto';

export interface Order {
  placedAt?: string;
  delivery: number;
  id: string;
  items: OrderLineDTO[];
  total: number;
}
