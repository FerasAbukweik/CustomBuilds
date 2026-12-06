import { HttpErrorResponse, HttpRequest } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { AuthService } from '../services/data/auth.service';
import { authInterceptor } from './auth.interceptor';

it('does not repeat a cart mutation under a different account after refresh', async () => {
  const account = signal({ id: 'first' });
  const refresh = () => {
    account.set({ id: 'second' });
    return of(true);
  };
  TestBed.configureTestingModule({
    providers: [{ provide: AuthService, useValue: { account, refresh } }],
  });
  const error = new HttpErrorResponse({ status: 401 });
  const next = vi.fn(() => throwError(() => error));
  const request = new HttpRequest('POST', '/api/cart/items', { quantity: 1 });

  const result = TestBed.runInInjectionContext(() => authInterceptor(request, next));
  await expect(firstValueFrom(result)).rejects.toBe(error);
  expect(next).toHaveBeenCalledTimes(1);
});

it('clears the account when the retried request still returns 401', async () => {
  const account = signal({ id: 'first' });
  const expireSession = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      { provide: AuthService, useValue: { account, refresh: () => of(true), expireSession } },
    ],
  });
  const error = new HttpErrorResponse({ status: 401 });
  const next = vi.fn(() => throwError(() => error));
  const request = new HttpRequest('GET', '/api/auth/me');

  const result = TestBed.runInInjectionContext(() => authInterceptor(request, next));
  await expect(firstValueFrom(result)).rejects.toBe(error);
  expect(next).toHaveBeenCalledTimes(2);
  expect(expireSession).toHaveBeenCalledOnce();
});
