import { ControllerPreview } from '../../../../shared/components/controller-preview/controller-preview';
import { Component, input, output } from '@angular/core';
import { CartItemDTO } from '../../../../core/dtos/cart/cart-item.dto';
import { controllerLineDetails } from '../../../../core/utils/controller-line-details';
import { CurrencyPipe } from '@angular/common';

@Component({
  selector: 'cb-cart-line',
  imports: [ControllerPreview, CurrencyPipe],
  styles: [':host { display: block; } :host(:last-child) article { border-bottom: 0; }'],
  templateUrl: './cart-line.html',
})
export class CartLine {
  readonly line = input.required<CartItemDTO>();
  readonly unavailable = input.required<boolean>();
  readonly editBuild = output<void>();
  readonly quantityChanged = output<number>();
  protected readonly lineDetails = controllerLineDetails;
}
