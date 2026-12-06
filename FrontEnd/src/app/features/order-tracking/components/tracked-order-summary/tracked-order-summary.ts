import { ControllerPreview } from '../../../../shared/components/controller-preview/controller-preview';
import { Component, input } from '@angular/core';
import { OrderDTO } from '../../../../core/dtos/orders/order.dto';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cb-tracked-order-summary',
  imports: [ControllerPreview, CurrencyPipe, RouterLink],
  templateUrl: './tracked-order-summary.html',
})
export class TrackedOrderSummary {
  readonly purchase = input.required<OrderDTO>({ alias: 'order' });
}
