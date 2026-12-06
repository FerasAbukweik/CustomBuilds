import { skipAuthRefresh } from './skip-auth-refresh';
import { HttpErrorResponse, type HttpHandlerFn, type HttpRequest } from '@angular/common/http';
import { Injector, inject } from '@angular/core';
import { catchError, switchMap, tap, throwError } from 'rxjs';
import { AuthService } from '../services/data/auth.service';

const anonymousEndpoints = new Set([
  '/api/auth/login',
  '/api/auth/register',
  '/api/auth/logout',
  '/api/auth/refresh-token',
]);

export function authInterceptor(request: HttpRequest<unknown>, next: HttpHandlerFn) {
  if (
    !request.url.startsWith('/api/') ||
    anonymousEndpoints.has(request.url) ||
    request.context.get(skipAuthRefresh)
  )
    return next(request);

  const injector = inject(Injector);
  const mutation = request.method !== 'GET' && request.method !== 'HEAD';
  const owner = mutation ? injector.get(AuthService).account()?.id : undefined;

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401)
        return throwError(() => error);

      const auth = injector.get(AuthService);
      const sameAccount = () => !mutation || auth.account()?.id === owner;
      if (!sameAccount()) return throwError(() => error);

      return auth.refresh().pipe(
        switchMap((refreshed) => {
          if (!refreshed) return throwError(() => error);

          if (!sameAccount() || (mutation && !owner)) return throwError(() => error);

          const retriedAccount = auth.account();
          return next(request).pipe(
            tap({
              error: (retryError) => {
                if (
                  retryError instanceof HttpErrorResponse &&
                  retryError.status === 401 &&
                  auth.account() === retriedAccount
                ) {
                  auth.expireSession();
                }
              },
            }),
          );
        }),
      );
    }),
  );
}
