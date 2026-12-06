import type { CustomerDTO } from '../customers/customer.dto';
import type { OrderDTO } from './order.dto';

export interface AdminOrderDTO extends OrderDTO {
  customer: Pick<CustomerDTO, 'name' | 'email'> | null;
}
