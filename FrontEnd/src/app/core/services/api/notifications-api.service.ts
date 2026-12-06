import { tap } from 'rxjs';
import { injectCachedGet, PageReadCache } from '../local/page-read-cache';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type { NotificationDTO } from '../../dtos/orders/notification.dto';
import type { LazyRequestDTO } from '../../dtos/pagination/lazy-request.dto';
import type { LazyResponseDTO } from '../../dtos/pagination/lazy-response.dto';

@Injectable({ providedIn: 'root' })
export class NotificationsApiService {
  private readonly http = inject(HttpClient);
  private readonly cache = inject(PageReadCache);
  private readonly read = injectCachedGet('notifications');
  private readonly url = '/api/notifications';

  list(page: LazyRequestDTO) {
    return this.read<LazyResponseDTO<NotificationDTO>>(this.url, { params: { ...page } });
  }

  markAllRead() {
    return this.http.patch<void>(this.url + '/read', null).pipe(
      tap(() => this.cache.invalidate('notifications')),
    );
  }
}
