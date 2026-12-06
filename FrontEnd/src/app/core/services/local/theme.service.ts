import { DOCUMENT } from '@angular/common';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';

type Theme = 'light' | 'dark';
const storageKey = 'cb.theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly window = this.document.defaultView;
  private readonly dark = signal(false);
  readonly isDark = this.dark.asReadonly();
  private preference = this.readPreference();

  constructor() {
    this.apply();
    const listeners = new AbortController();
    const options = { signal: listeners.signal };
    this.window?.addEventListener(
      'storage',
      (event) => {
        if (event.key === storageKey || event.key === null) {
          this.preference = this.readPreference();
          this.apply();
        }
      },
      options,
    );
    inject(DestroyRef).onDestroy(() => listeners.abort());
  }

  toggle(): void {
    this.preference = this.dark() ? 'light' : 'dark';
    this.apply();

    try {
      this.window?.localStorage.setItem(storageKey, this.preference);
    } catch {
      // The current tab still keeps the selection when storage is unavailable.
    }
  }

  private readPreference(): Theme | null {
    try {
      const value = this.window?.localStorage.getItem(storageKey);
      return value === 'light' || value === 'dark' ? value : null;
    } catch {
      return null;
    }
  }

  private apply(): void {
    const dark = this.preference === 'dark';
    this.document.documentElement.classList.toggle('darktheme', dark);
    this.dark.set(dark);
  }
}
