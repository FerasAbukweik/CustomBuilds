import { tap } from 'rxjs';
import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type { ControllerDesignDTO } from '../../dtos/controllers/controller-design.dto';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import type { LazyResponseDTO } from '../../dtos/pagination/lazy-response.dto';
import type { ControllerType } from '../../models/controller-type';

export type PublishDesign = Pick<ControllerDesignDTO, 'name' | 'description'> & {
  platform: ControllerType;
  optionIds: string[];
};

@Injectable({ providedIn: 'root' })
export class DesignsApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('designs');

  list(platform: ControllerType, page: LazyRequestDTO, admin = false, search = '') {
    return this.read<LazyResponseDTO<ControllerDesignDTO>>(admin ? '/api/designs/admin' : '/api/designs', {
      params: { ...page, platform, ...(search ? { search } : {}) },
    });
  }

  get(id: string) {
    return this.read<ControllerDesignDTO>('/api/designs/' + encodeURIComponent(id));
  }

  publish(input: PublishDesign) {
    return this.http.post<ControllerDesignDTO>('/api/designs', input).pipe(
      tap(() => this.cache.invalidate('designs')),
    );
  }

  save(design: ControllerDesignDTO) {
    const { name, description, published, selected, version } = design;
    return this.http.put<string>('/api/designs/' + encodeURIComponent(design.id), {
      name,
      description,
      published,
      selected,
      version,
    }).pipe(
      tap(() => this.cache.invalidate('designs', 'parts', 'cart', 'orders')),
    );
  }
}
