import { tap } from 'rxjs';
import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { PartInventoryDTO } from '../../dtos/controllers/part-inventory.dto';
import type { ControllerPriceDTO } from '../../dtos/controllers/controller-price.dto';
import type { PartInputDTO } from '../../dtos/controllers/part-input.dto';
import type { ControllerType } from '../../models/controller-type';
import type { LazyResponseDTO } from '../../dtos/pagination/lazy-response.dto';
import type { PartOptionDTO } from '../../dtos/controllers/part-option.dto';

@Injectable({ providedIn: 'root' })
export class ControllerPartsApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('parts');
  private readonly url = '/api/controller-parts';

  studio(platform: ControllerType) {
    return this.read<PartInventoryDTO[]>(this.url + '/studio/' + platform);
  }

  price(platform: ControllerType) {
    return this.read<ControllerPriceDTO>('/api/controllers/' + platform);
  }

  createPart(controllerId: string, name: string, side: PartInventoryDTO['side'], displayOrder: number) {
    return this.http.post<PartInventoryDTO>(this.url, { controllerId, name, side, displayOrder }).pipe(
      tap(() => this.cache.invalidate('parts')),
    );
  }

  options(partId: string, page: LazyRequestDTO, position?: number) {
    return this.read<LazyResponseDTO<PartOptionDTO>>(this.url + '/options', {
      params: { partId, ...page, ...(position === undefined ? {} : { position }) },
    });
  }

  selectedOptions(designId: string) {
    return this.read<PartOptionDTO[]>(this.url + '/options/selected/' + encodeURIComponent(designId));
  }

  lowStock() {
    return this.read<LazyResponseDTO<Pick<PartOptionDTO, 'name' | 'stock'>>>(
      this.url + '/low-stock',
    );
  }

  savePrice({ platform, version }: ControllerPriceDTO, basePrice: number) {
    return this.http.put<string>('/api/controllers/' + platform, {
      basePrice,
      version,
    }).pipe(
      tap(() => this.cache.invalidate('parts', 'designs', 'cart')),
    );
  }

  save(inventory: PartInventoryDTO, id: string | null, option: PartInputDTO, thumbnail?: File | null) {
    const form = new FormData();
    form.set('PartId', inventory.id);
    form.set('Version', inventory.version);
    if (id !== null) form.set('Id', id);
    form.set('Option.Name', option.name);
    form.set('Option.Price', String(option.price));
    form.set('Option.Stock', String(option.stock));
    form.set('Option.Visible', String(option.visible));
    if (thumbnail) form.set('Option.Thumbnail', thumbnail);
    if (thumbnail === null) form.set('Option.RemoveThumbnail', 'true');

    return this.http.put<{ version: string; id: string; position: number; thumbnail: string }>(this.url, form).pipe(
      tap(() => this.cache.invalidate('parts', 'designs', 'cart')),
    );
  }
}
