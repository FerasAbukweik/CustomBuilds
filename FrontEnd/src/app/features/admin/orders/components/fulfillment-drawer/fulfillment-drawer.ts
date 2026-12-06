import { ControllerPreview } from '../../../../../shared/components/controller-preview/controller-preview';
import {
  Component,
  input,
  output,
  inject,
  linkedSignal,
  viewChild,
  afterNextRender,
  ElementRef,
  Injector,
} from '@angular/core';
import { AdminOrderDTO } from '../../../../../core/dtos/orders/admin-order.dto';
import { FulfillmentDTO } from '../../../../../core/dtos/orders/fulfillment.dto';
import { OrderStatus } from '../../../../../core/models/order-status';
import { orderStatusText, orderStatuses } from '../../../../../core/utils/order-tracking.data';
import { Drawer } from '../../../../../shared/components/drawer/drawer';
import { CurrencyPipe } from '@angular/common';

@Component({
  selector: 'cb-fulfillment-drawer',
  imports: [ControllerPreview, CurrencyPipe, Drawer],
  templateUrl: './fulfillment-drawer.html',
})
export class FulfillmentDrawer {
  readonly purchase = input.required<AdminOrderDTO>({ alias: 'order' });
  readonly error = input.required<string>();
  readonly closed = output<void>();
  readonly advance = output<FulfillmentDTO>();
  protected readonly shipping = linkedSignal({
    source: () => this.purchase().version,
    computation: () => false,
  });
  protected readonly orderStatusText = orderStatusText;
  protected readonly orderStatuses = orderStatuses;
  protected readonly OrderStatus = OrderStatus;
  protected readonly carriers = ['FedEx Express', 'DHL Express', 'UPS Ground', 'USPS'];
  private readonly injector = inject(Injector);
  private readonly carrierField = viewChild<ElementRef<HTMLSelectElement>>('carrierField');

  protected openShipment(): void {
    this.shipping.set(true);
    afterNextRender(() => this.carrierField()?.nativeElement.focus(), { injector: this.injector });
  }

  protected saveShipment(event: SubmitEvent, carrier: string, trackingNumber: string): void {
    event.preventDefault();
    const number = trackingNumber.trim();
    if (carrier && number)
      this.advance.emit({ stage: OrderStatus.Shipped, carrier, trackingNumber: number });
  }
}
