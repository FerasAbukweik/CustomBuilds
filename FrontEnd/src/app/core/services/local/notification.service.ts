import { apiError } from '../../utils/api-error';
import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly currentMessage = signal<string | null>(null);
  private timeout?: ReturnType<typeof setTimeout>;

  readonly isError = signal(false);
  readonly message = this.currentMessage.asReadonly();

  show(message: string, isError = false): void {
    this.isError.set(isError);
    clearTimeout(this.timeout);
    this.currentMessage.set(message);
    this.timeout = setTimeout(() => this.dismiss(), 3000);
  }

  showError(error: unknown, fallback: string): string {
    const message = apiError(error, fallback);
    this.show(message, true);
    return message;
  }

  dismiss(): void {
    clearTimeout(this.timeout);
    this.timeout = undefined;
    this.currentMessage.set(null);
  }
}
