import { DestroyRef, inject, untracked, type WritableSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import type { Observable } from 'rxjs';
import { apiError } from './api-error';
import { NotificationService } from '../services/local/notification.service';

export function injectViewRequest() {
  const destroy = inject(DestroyRef);
  const notifications = inject(NotificationService);

  return <T>(
    request: Observable<T>,
    message: string,
    errorText?: WritableSignal<string>,
    next?: (value: T) => void,
  ) =>
    untracked(() => {
      errorText?.set('');
      return request.pipe(takeUntilDestroyed(destroy)).subscribe({
        next,
        error: (error) => {
          if (errorText) errorText.set(apiError(error, message));
          else notifications.showError(error, message);
        },
      });
    });
}
