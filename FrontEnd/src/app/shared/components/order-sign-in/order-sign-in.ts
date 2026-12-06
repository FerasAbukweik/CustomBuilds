import { Component, signal } from '@angular/core';
import { AccountDialog } from '../account-dialog/account-dialog';
import { StorefrontEmpty } from '../storefront-empty/storefront-empty';

@Component({
  selector: 'cb-order-sign-in',
  imports: [AccountDialog, StorefrontEmpty],
  template: `
    <cb-storefront-empty
      heading="Log in to view your orders"
      description="See your purchases, review order items, and track deliveries from your account."
    >
      <button
        type="button"
        class="action-pill action-pill-primary min-w-36 gap-2"
        aria-haspopup="dialog"
        (click)="showAccount.set(true)"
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
          <path d="M13 4h5a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-5m-4-12 4 4-4 4m4-4H4" />
        </svg>
        Log in
      </button>
    </cb-storefront-empty>
    @defer (when showAccount()) {
      @if (showAccount()) {
        <cb-account-dialog (closed)="showAccount.set(false)" />
      }
    }
  `,
})
export class OrderSignIn {
  protected readonly showAccount = signal(false);
}
