export interface CustomerDTO {
  id: string;
  name: string;
  email: string;
  phone: string;
  address: string;
  joined: string;
  orderIds: string[];
  total: number;
  activeOrders: number;
}
