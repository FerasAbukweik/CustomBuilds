import type { CartItemDTO } from '../dtos/cart/cart-item.dto';

export interface CartEdit {
  saved?: CartItemDTO;
  revision: number;
}
