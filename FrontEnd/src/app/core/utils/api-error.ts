import { HttpErrorResponse } from '@angular/common/http';

export function apiError(
  error: unknown,
  fallback: string): string {
  if (error instanceof HttpErrorResponse) {
    if (typeof error.error?.detail === 'string') return error.error.detail;
    if (error.status === 0 || error.status === 502 || error.status === 503) {
      return 'The server is unavailable. Try again shortly.';
    }
  }

  return fallback;
}
