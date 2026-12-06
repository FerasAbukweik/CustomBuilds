import { OrderStatus } from '../models/order-status';

export const orderStatusText: Record<OrderStatus, { label: string; details: string }> = {
  [OrderStatus.Placed]: { label: 'Order placed', details: 'Your order has been received.' },
  [OrderStatus.Preparing]: { label: 'Preparing', details: 'We’re getting your order ready.' },
  [OrderStatus.Shipped]: { label: 'Shipped', details: 'Your order is on its way.' },
  [OrderStatus.Delivered]: { label: 'Delivered', details: 'Your order has been delivered.' },
};

export const orderStatuses = Object.values(OrderStatus).filter(
  (value): value is OrderStatus => typeof value === 'number',
);
