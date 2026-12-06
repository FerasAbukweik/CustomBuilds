export interface OrderNotification {
  id: string;
  orderId: string;
  title: string;
  description: string;
  time?: Date;
  unread: boolean;
}
