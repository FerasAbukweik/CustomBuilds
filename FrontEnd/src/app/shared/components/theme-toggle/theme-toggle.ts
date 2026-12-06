import { Component, inject } from '@angular/core';
import { ThemeService } from '../../../core/services/local/theme.service';

@Component({
  selector: 'cb-theme-toggle',
  host: { class: 'inline-flex shrink-0' },
  template: `
    <button
      type="button"
      class="header-icon-button"
      aria-label="Dark theme"
      [attr.aria-pressed]="theme.isDark()"
      [title]="theme.isDark() ? 'Switch to light theme' : 'Switch to dark theme'"
      (click)="theme.toggle()"
    >
      <svg
        class="size-4"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        stroke-width="1.8"
        stroke-linecap="round"
        stroke-linejoin="round"
        aria-hidden="true"
      >
        @if (theme.isDark()) {
          <circle cx="12" cy="12" r="4" />
          <path
            d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.4 1.4m11.2 11.2L19 19M5 19l1.4-1.4M17.6 6.4 19 5"
          />
        } @else {
          <path d="M20.9 13a9 9 0 0 1-9.9-9.9A9 9 0 1 0 20.9 13Z" />
        }
      </svg>
    </button>
  `,
})
export class ThemeToggle {
  protected readonly theme = inject(ThemeService);
}
