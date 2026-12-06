import { skipAuthRefresh } from '../../interceptors/skip-auth-refresh';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { AccountDTO } from '../../dtos/accounts/account.dto';
import type { RegisterDTO } from '../../dtos/accounts/register.dto';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);

  me(retry = true) {
    return this.http.get<AccountDTO>('/api/auth/me', {
      context: new HttpContext().set(skipAuthRefresh, !retry),
    });
  }

  isAdmin() {
    return this.http.get<void>('/api/auth/is-admin', {
      context: new HttpContext().set(skipAuthRefresh, true),
    });
  }

  register(input: RegisterDTO) {
    return this.http.post<AccountDTO>('/api/auth/register', input);
  }

  login(identifier: string, password: string) {
    return this.http.post<AccountDTO>('/api/auth/login', { identifier, password });
  }

  refresh() {
    return this.http.post<AccountDTO>('/api/auth/refresh-token', {});
  }

  logout() {
    return this.http.post<void>('/api/auth/logout', {});
  }
}
