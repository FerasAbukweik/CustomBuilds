import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';

@Component({
  selector: 'cb-order-summary',
  imports: [CurrencyPipe],
  host: { class: 'block min-w-0' },
  template: `
    <aside class="panel border-2 shadow-card-glass" aria-label="Order summary">
      <h2 class="mb-5 border-b border-graphite/12 pb-4">Order Summary</h2>
      <ng-content select="[summary-items]" />
      <dl class="text-sm text-muted">
        <div class="my-3 flex items-baseline justify-between gap-3">
          <dt>Subtotal</dt>
          <dd class="font-bold text-price">
            {{ subtotal() | currency }}
          </dd>
        </div>
        <div class="my-3 flex items-baseline justify-between gap-3">
          <dt>Delivery</dt>
          <dd class="font-bold">
            {{ delivery() === null ? 'Calculated at checkout' : (delivery() | currency) }}
          </dd>
        </div>
        <div
          class="mt-5 mb-4 flex items-baseline justify-between gap-3 border-t border-graphite/12 pt-5 text-base font-bold text-ink"
        >
          <dt>{{ delivery() === null ? 'Estimated total' : 'Total' }}</dt>
          <dd class="text-price">
            {{ subtotal() + (delivery() ?? 0) | currency }}
          </dd>
        </div>
      </dl>
      <ng-content />
    </aside>
  `,
})
export class OrderSummary {
  readonly subtotal = input.required<number>();
  readonly delivery = input<number | null>(null);
}
