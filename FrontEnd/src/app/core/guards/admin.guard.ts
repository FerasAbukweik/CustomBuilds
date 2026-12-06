import { inject } from '@angular/core';
import { Router, type GuardResult } from '@angular/router';
import { AuthService } from '../services/data/auth.service';

export async function adminGuard(): Promise<GuardResult> {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.ready();

  return auth.isAdmin() || router.createUrlTree(['/'], { queryParams: { login: 'admin' } });
}
