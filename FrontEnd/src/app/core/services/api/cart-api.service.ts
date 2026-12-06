import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import { map, tap } from 'rxjs';
import type { ControllerPreviewDTO } from '../../dtos/controllers/controller-preview.dto';
import { designOptionLayers } from '../../utils/build-preview';
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { AddCartItemDTO } from '../../dtos/cart/add-cart-item.dto';
import type { CartPageDTO } from '../../dtos/cart/cart-page.dto';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import type { CartItemDTO } from '../../dtos/cart/cart-item.dto';

type CartPageResponse = Omit<CartPageDTO, 'data'> & {
  data: (Omit<CartItemDTO, 'optionIds' | 'layers'> & {
    preview?: ControllerPreviewDTO | null;
  })[];
};

@Injectable({ providedIn: 'root' })
export class CartApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('cart');
  private readonly url = '/api/cart';

  list(page: LazyRequestDTO, search = '') {
    return this.read<CartPageResponse>(this.url, {
      params: { ...page, ...(search ? { search } : {}) },
    }).pipe(map(({ data, ...summary }): CartPageDTO => ({
      ...summary,
      data: data.map(({ preview, ...item }) => preview ? {
        ...item,
        platform: preview.platform,
        optionIds: Object.fromEntries(preview.options.map(({ part, id }) => [part, id])),
        layers: designOptionLayers(preview.options),
      } : item),
    })));
  }

  add(input: AddCartItemDTO) {
    return this.http.post<Pick<CartItemDTO, 'key' | 'qty' | 'price'>>(this.url + '/items', input).pipe(
      tap(() => this.cache.invalidate('cart', 'accessories')),
    );
  }

  quantity(
    id: string,
    quantity: number) {
    return this.http.put<void>(this.url + '/items/' + encodeURIComponent(id), {
      quantity,
    }).pipe(
      tap(() => this.cache.invalidate('cart', 'accessories')),
    );
  }

}
