import { OrderStatus } from '../../models/order-status';
export interface AdminOrderFiltersDTO {
  accountId?: string;
  orderId?: string;
  status?: OrderStatus;
  fromDate?: string;
  search?: string;
}
