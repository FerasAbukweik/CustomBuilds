import { tap } from 'rxjs';
import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import type { ControllerType } from '../../models/controller-type';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { AccessoryDTO } from '../../dtos/accessories/accessory.dto';
import type { AccessoryInput } from '../../dtos/accessories/accessory-input.dto';
import type { LazyResponseDTO } from '../../dtos/pagination/lazy-response.dto';

@Injectable({ providedIn: 'root' })
export class AccessoriesApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('accessories');
  private readonly url = '/api/accessories';

  adminPage(
    page: LazyRequestDTO,
    search: string) {
    return this.read<LazyResponseDTO<AccessoryDTO>>(this.url + '/admin', {
      params: { ...page, ...(search ? { search } : {}) },
    });
  }

  preview(platform: ControllerType, page: LazyRequestDTO, search = '') {
    return this.read<LazyResponseDTO<AccessoryDTO>>(this.url, { params: { ...page, platform, ...(search ? { search } : {}) } });
  }

  get(id: string) {
    return this.read<AccessoryDTO>(this.url + '/' + encodeURIComponent(id));
  }

  create(product: AccessoryInput, image?: File | null) {
    return this.http.post<AccessoryDTO>(this.url, this.productForm(product, image)).pipe(
      tap(() => this.cache.invalidate('accessories')),
    );
  }

  update(
    item: AccessoryDTO,
    product: AccessoryInput,
    image?: File | null) {
    const form = this.productForm(product, image, 'Product.');
    form.set('Version', item.version);
    return this.http.put<Pick<AccessoryDTO, 'version' | 'image'>>(this.itemUrl(item), form).pipe(
      tap(() => this.cache.invalidate('accessories', 'cart', 'orders')),
    );
  }

  setAvailability(
    item: AccessoryDTO,
    enabled: boolean) {
    return this.http.patch<string>(this.itemUrl(item) + '/availability', {
      version: item.version,
      enabled,
    }).pipe(
      tap(() => this.cache.invalidate('accessories', 'cart')),
    );
  }

  private productForm(product: AccessoryInput, image?: File | null, prefix = '') {
    const form = new FormData();
    form.set(prefix + 'Platform', String(product.platform));
    form.set(prefix + 'Name', product.name);
    form.set(prefix + 'Category', product.category);
    form.set(prefix + 'Price', String(product.price));
    form.set(prefix + 'Description', product.description ?? '');
    if (image) form.set(prefix + 'Image', image);
    if (image === null) form.set(prefix + 'RemoveImage', 'true');
    return form;
  }

  private itemUrl(item: AccessoryDTO): string {
    return this.url + '/' + encodeURIComponent(item.id);
  }
}
