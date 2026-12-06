import {
  ApplicationConfig,
  DEFAULT_CURRENCY_CODE,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withInMemoryScrolling } from '@angular/router';

import { apiRequestInterceptor } from './core/interceptors/api-request.interceptor';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { routes } from './app.routes';
import { AuthService } from './core/services/data/auth.service';
import { ThemeService } from './core/services/local/theme.service';

export const appConfig: ApplicationConfig = {
  providers: [
    { provide: DEFAULT_CURRENCY_CODE, useValue: 'JOD' },
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([apiRequestInterceptor, authInterceptor])),
    provideAppInitializer(() => {
      inject(ThemeService);
      return inject(AuthService).ready();
    }),
    provideRouter(
      routes,
      withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }),
    ),
  ],
};
