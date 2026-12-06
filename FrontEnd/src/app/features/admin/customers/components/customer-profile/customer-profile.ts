import { Component, input, linkedSignal } from '@angular/core';
import { CustomerDTO } from '../../../../../core/dtos/customers/customer.dto';
import { CurrencyPipe, DatePipe } from '@angular/common';

@Component({
  selector: 'cb-customer-profile',
  imports: [CurrencyPipe, DatePipe],
  templateUrl: './customer-profile.html',
})
export class CustomerProfile {
  readonly profile = input.required<CustomerDTO & { initials: string }>({ alias: 'customer' });
  protected readonly copied = linkedSignal({
    source: () => this.profile().id,
    computation: (): string => '',
  });

  protected async copyEmail(email: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(email);
      this.copied.set('Email copied');
    } catch {
      this.copied.set('Select the email address to copy it.');
    }
  }
}
