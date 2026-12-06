import { Component, input, output, model } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { ShippingAddressPicker } from '../shipping-address-picker/shipping-address-picker';

@Component({
  selector: 'cb-checkout-steps',
  imports: [CurrencyPipe, ShippingAddressPicker],
  styleUrl: './checkout-steps.css',
  templateUrl: './checkout-steps.html',
})
export class CheckoutSteps {
  readonly accountEmail = input.required<string>();
  readonly subtotal = input.required<number>();
  readonly address = model.required<string>();
  readonly delivery = model.required<number>();
  readonly step = model.required<number>();
  readonly error = input.required<string>();
  readonly paymentContinued = output<void>();
  readonly placed = output<void>();
  protected readonly expressDeliveryFee = 8;

  protected continueToDelivery(event: SubmitEvent): void {
    event.preventDefault();
    const address = this.address().trim();
    if (!address) return;

    this.address.set(address);
    this.step.set(2);
  }

  protected continueToPayment(): void {
    this.paymentContinued.emit();
    this.step.set(3);
  }
}
