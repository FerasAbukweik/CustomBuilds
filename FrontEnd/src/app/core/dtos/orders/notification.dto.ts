import type { OrderStatus } from '../../models/order-status';

export interface NotificationDTO {
  id: string;
  orderId: string;
  status: OrderStatus;
  createdAt: string;
  isRead: boolean;
}
