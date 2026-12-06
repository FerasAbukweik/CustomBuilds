import { firstValueFrom } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { afterEach, beforeEach, vi } from 'vitest';
import type { AccountDTO } from '../../dtos/accounts/account.dto';
import { AuthApiService } from '../api/auth-api.service';
import { AuthService } from './auth.service';

const shopper: AccountDTO = {
  id: 'first',
  email: 'first@example.test',
};

describe('Session changes', () => {
  const reload = vi.fn();

  beforeEach(() => {
    localStorage.clear();
    reload.mockReset();
    TestBed.configureTestingModule({
      providers: [{ provide: DOCUMENT, useValue: { location: { reload } } }],
    });
  });

  afterEach(() => vi.restoreAllMocks());

  it('can restore and clear a verified account when browser storage is blocked', async () => {
    const write = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('Storage is blocked', 'SecurityError');
    });
    const remove = vi.spyOn(Storage.prototype, 'removeItem').mockImplementation(() => {
      throw new DOMException('Storage is blocked', 'SecurityError');
    });
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthApiService,
          useValue: { me: () => of(shopper), isAdmin: () => of(undefined) },
        },
      ],
    });

    const auth = TestBed.inject(AuthService);
    await auth.ready();
    expect(auth.account()).toEqual(shopper);
    expect(write).toHaveBeenCalled();

    auth.clearAccount();
    expect(auth.account()).toBeNull();
    expect(remove).toHaveBeenCalled();
  });

  it('persists the account verified by /me and clears it if authentication expires', async () => {
    const admin = { ...shopper };
    const me = vi.fn().mockReturnValueOnce(of(shopper)).mockReturnValueOnce(of(admin));
    const isAdmin = vi
      .fn()
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 403 })))
      .mockReturnValueOnce(of(undefined));
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthApiService,
          useValue: {
            me,
            isAdmin,
            login: () => of(shopper),
            refresh: () => throwError(() => new HttpErrorResponse({ status: 401 })),
          },
        },
      ],
    });

    const auth = TestBed.inject(AuthService);
    await auth.ready();
    expect(auth.isAdmin()).toBe(false);
    await firstValueFrom(auth.login('first@example.test', 'password'));
    expect(me).toHaveBeenLastCalledWith(false);
    expect(auth.account()).toEqual(admin);
    expect(auth.isAdmin()).toBe(true);
    expect(JSON.parse(localStorage.getItem('cb.account')!)).toEqual(admin);

    expect(await firstValueFrom(auth.refresh())).toBe(false);
    expect(auth.account()).toBeNull();
    expect(auth.isAdmin()).toBe(false);
    expect(localStorage.getItem('cb.account')).toBeNull();
    expect(reload).toHaveBeenCalledOnce();
  });

  it('finishes a pending refresh before sending logout', async () => {
    const response = new Subject<AccountDTO>();
    const logout = vi.fn(() => of(undefined));
    const refresh = vi.fn(() => response);
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthApiService,
          useValue: { me: () => of(shopper), isAdmin: () => of(undefined), logout, refresh },
        },
      ],
    });
    const auth = TestBed.inject(AuthService);
    await auth.ready();
    const pending = firstValueFrom(auth.refresh());
    const concurrent = firstValueFrom(auth.refresh());
    const signedOut = firstValueFrom(auth.logout());
    await vi.waitFor(() => expect(refresh).toHaveBeenCalledOnce());
    expect(logout).not.toHaveBeenCalled();

    response.next(shopper);
    expect(await pending).toBe(true);
    expect(await concurrent).toBe(true);
    expect(refresh).toHaveBeenCalledOnce();
    await signedOut;
    expect(logout).toHaveBeenCalledOnce();
    expect(reload).toHaveBeenCalledOnce();
    expect(auth.account()).toBeNull();
  });

  it('clears a signed-in account and reloads when refresh fails', async () => {
    const error = new HttpErrorResponse({ status: 503 });
    TestBed.configureTestingModule({
      providers: [
        {
          provide: AuthApiService,
          useValue: {
            me: () => of(shopper),
            isAdmin: () => throwError(() => new HttpErrorResponse({ status: 403 })),
            refresh: () => throwError(() => error),
          },
        },
      ],
    });
    const auth = TestBed.inject(AuthService);
    await auth.ready();

    await expect(firstValueFrom(auth.refresh())).rejects.toBe(error);
    expect(auth.account()).toBeNull();
    expect(reload).toHaveBeenCalledOnce();

    // Reopening the site as a guest must not start a reload loop.
    await expect(firstValueFrom(auth.refresh())).rejects.toBe(error);
    expect(reload).toHaveBeenCalledOnce();
  });
});
