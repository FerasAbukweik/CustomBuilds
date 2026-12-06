import { PageReadCache } from '../local/page-read-cache';
import { defer, firstValueFrom, type Observable } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT, DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { AccountDTO } from '../../dtos/accounts/account.dto';
import type { RegisterDTO } from '../../dtos/accounts/register.dto';
import { AuthApiService } from '../api/auth-api.service';
import { apiError } from '../../utils/api-error';

export class AuthError extends Error {
  constructor(
    readonly reason: 'credentials' | 'emailTaken' | 'phoneTaken',
    message: string,
  ) {
    super(message);
  }
}

const accountStorageKey = 'cb.account';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly cache = inject(PageReadCache);
  private readonly api = inject(AuthApiService);
  private readonly session = signal<AccountDTO | null>(null);
  private readonly admin = signal(false);
  private readonly initialized: Promise<void>;
  private refreshRequest?: Promise<boolean>;
  private readonly document = inject(DOCUMENT);

  readonly isAdmin = this.admin.asReadonly();
  readonly account = this.session.asReadonly();
  readonly accountEmail = computed(() => this.session()?.email ?? null);
  readonly signInDialogOpen = signal(false);

  constructor() {
    const window = this.document.defaultView;
    const onStorage = (event: StorageEvent) => {
      if (event.key === accountStorageKey || event.key === null) window?.location.reload();
    };
    window?.addEventListener('storage', onStorage);
    inject(DestroyRef).onDestroy(() => window?.removeEventListener('storage', onStorage));

    this.initialized = this.restore();
  }

  ready(): Promise<void> {
    return this.initialized;
  }

  refresh() {
    return defer(() => {
      if (this.refreshRequest) return this.refreshRequest;

      this.refreshRequest = this.refreshToken().finally(() => {
        this.refreshRequest = undefined;
      });
      return this.refreshRequest;
    });
  }

  login(identifier: string, password: string) {
    return this.authenticate(this.api.login(identifier, password));
  }

  register(details: RegisterDTO) {
    return this.authenticate(this.api.register(details));
  }

  logout() {
    return defer(async () => {
      await this.ready();
      await this.refreshRequest?.catch(() => undefined);
      try {
        await firstValueFrom(this.api.logout());
      } catch (error) {
        if (!this.isUnauthorized(error)) throw error;
      }

      this.clearAccount();
      this.document.location.reload();
    });
  }

  clearAccount(): void {
    this.setAccount(null, false);
  }

  private async restore(): Promise<void> {
    try {
      await this.loadAccount();
    } catch {
      this.clearAccount();
    }
  }

  private authenticate(request: Observable<AccountDTO>) {
    return defer(async () => {
      await this.ready();
      try {
        await firstValueFrom(request);
      } catch (error) {
        const message = apiError(error, 'Could not sign in. Check the information and try again.');
        const reason = error instanceof HttpErrorResponse ? error.error?.code : undefined;
        if (reason === 'credentials' || reason === 'emailTaken' || reason === 'phoneTaken') {
          throw new AuthError(reason, message);
        }

        throw new Error(message);
      }

      try {
        await this.loadAccount(false);
      } catch (error) {
        this.clearAccount();
        throw error;
      }
    });
  }

  expireSession(): void {
    let wasSignedIn = this.session() !== null;
    try {
      wasSignedIn ||= localStorage.getItem(accountStorageKey) !== null;
    } catch {
      // The active account still identifies a session when storage is blocked.
    }

    this.clearAccount();
    if (wasSignedIn) this.document.location.reload();
  }

  private async refreshToken(): Promise<boolean> {
    try {
      const account = await firstValueFrom(this.api.refresh());
      if (this.session()) await this.saveAccount(account);
      return true;
    } catch (error) {
      this.expireSession();
      if (!this.isUnauthorized(error)) throw error;

      return false;
    }
  }

  private async loadAccount(retry = true): Promise<void> {
    await this.saveAccount(await firstValueFrom(this.api.me(retry)));
  }

  private async saveAccount(account: AccountDTO): Promise<void> {
    let isAdmin = false;
    try {
      await firstValueFrom(this.api.isAdmin());
      isAdmin = true;
    } catch (error) {
      if (this.isUnauthorized(error)) throw error;
    }

    this.setAccount(account, isAdmin);
  }

  private setAccount(account: AccountDTO | null, isAdmin: boolean): void {
    const previous = this.session();
    if (previous?.id !== account?.id || this.admin() !== isAdmin) {
      this.cache.clear();
    }

    this.session.set(account);
    this.admin.set(isAdmin);

    try {
      if (account) localStorage.setItem(accountStorageKey, JSON.stringify(account));
      else localStorage.removeItem(accountStorageKey);
    } catch {
      // Cookie authentication still works when browser storage is unavailable.
    }
  }

  private isUnauthorized(error: unknown): boolean {
    return error instanceof HttpErrorResponse && error.status === 401;
  }
}
