import type { HttpHandlerFn, HttpRequest } from '@angular/common/http';

export function apiRequestInterceptor(
  request: HttpRequest<unknown>,
  next: HttpHandlerFn) {
  if (!request.url.startsWith('/api/')) return next(request);
  if (request.method === 'GET' || request.method === 'HEAD') return next(request);

  return next(request.clone({ setHeaders: { 'X-CustomBuilds-Request': '1' } }));
}
