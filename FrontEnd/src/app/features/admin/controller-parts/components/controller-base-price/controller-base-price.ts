import { Component, input, inject, linkedSignal, signal } from '@angular/core';
import { ControllerPriceDTO } from '../../../../../core/dtos/controllers/controller-price.dto';
import { ControllerPartsService } from '../../../../../core/services/data/controller-parts.service';
import { NotificationService } from '../../../../../core/services/local/notification.service';
import { finalize } from 'rxjs';

@Component({
  selector: 'cb-controller-base-price',
  templateUrl: './controller-base-price.html',
})
export class ControllerBasePrice {
  readonly price = input.required<ControllerPriceDTO>();
  readonly label = input.required<string>();
  private readonly service = inject(ControllerPartsService);
  private readonly notifications = inject(NotificationService);

  protected readonly savingPrice = signal(false);
  protected readonly priceError = linkedSignal({
    source: () => this.price().platform,
    computation: (): string => '',
  });
  protected readonly savedPrice = linkedSignal({
    source: () => this.price().platform,
    computation: () => false,
  });
  protected readonly priceInput = linkedSignal(() => this.price().basePrice.toString());
  protected savePrice(event: SubmitEvent, value: number): void {
    event.preventDefault();
    const price = this.price();
    if (!price || !Number.isFinite(value) || this.savingPrice()) return;

    this.savingPrice.set(true);
    this.savedPrice.set(false);
    this.priceError.set('');

    this.service
      .savePrice(price, value)
      .pipe(
        finalize(() => {
          this.savingPrice.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.notifications.show('Controller price updated');
          if (this.price().platform === price.platform) this.savedPrice.set(true);
        },
        error: (error) => {
          const message = this.notifications.showError(
            error,
            'The controller price could not be saved.',
          );
          if (this.price().platform === price.platform) this.priceError.set(message);
        },
      });
  }
}
