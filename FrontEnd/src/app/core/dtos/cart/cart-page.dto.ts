import type { CartItemDTO } from './cart-item.dto';
import type { LazyResponseDTO } from '../pagination/lazy-response.dto';

export interface CartPageDTO extends LazyResponseDTO<CartItemDTO> {
  subtotal: number;
  itemCount: number;
  unavailableCount: number;
}
