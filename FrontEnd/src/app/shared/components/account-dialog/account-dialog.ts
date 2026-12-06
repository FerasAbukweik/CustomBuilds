import { Component, computed, inject, input, output } from '@angular/core';
import { Dialog } from '../dialog/dialog';
import { PlatformService } from '../../../core/services/local/platform.service';
import { AccountForm } from './components/account-form/account-form';

@Component({
  selector: 'cb-account-dialog',
  imports: [AccountForm, Dialog],
  templateUrl: './account-dialog.html',
})
export class AccountDialog {
  readonly checkout = input<{ itemCount: number; subtotal: number }>();
  readonly closed = output<void>();
  readonly authenticated = output<void>();

  protected readonly platform = inject(PlatformService);
  protected readonly dialogLabel = computed(() =>
    this.checkout() ? 'Checkout account' : 'Account',
  );
}
