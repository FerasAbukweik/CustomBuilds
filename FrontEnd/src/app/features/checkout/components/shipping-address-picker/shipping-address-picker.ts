import { LoadingIndicator } from '../../../../shared/components/loading-indicator/loading-indicator';
import type { ShippingAddressDTO } from '../../../../core/dtos/orders/shipping-address.dto';
import { rollbackOnFailure } from '../../../../core/utils/rollback-on-failure';
import { Component, computed, effect, inject, model, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../../../core/services/data/auth.service';
import { OrdersService } from '../../../../core/services/data/orders.service';
import { injectViewRequest } from '../../../../core/utils/view-request';
import { Visable } from '../../../../shared/directives/visable/visable';

@Component({
  selector: 'cb-shipping-address-picker',
  imports: [LoadingIndicator, Visable],
  templateUrl: './shipping-address-picker.html',
})
export class ShippingAddressPicker {
  private readonly orders = inject(OrdersService);
  private readonly auth = inject(AuthService);
  private readonly observe = injectViewRequest();
  private readonly accountId = computed(() => this.auth.account()?.id);
  private readonly manualAddress = signal('');
  private readonly adding = signal(false);

  readonly address = model.required<string>();
  protected readonly addresses = signal<ShippingAddressDTO[]>([]);
  protected readonly full = computed(() => this.addresses().length >= 6);
  protected readonly removing = signal(false);
  protected readonly disableError = signal('');
  protected readonly loading = signal(false);
  protected readonly loaded = signal(false);
  protected readonly error = signal('');
  protected readonly showEntry = computed(() =>
    !this.full() && (this.adding() || this.addresses().length === 0
      || (this.address() !== '' && !this.addresses().some(({ text }) => text === this.address()))),
  );

  constructor() {
    effect(() => {
      this.accountId();
      this.addresses.set([]);
      this.loading.set(false);
      this.loaded.set(false);
      this.removing.set(false);
      this.disableError.set('');
      this.adding.set(false);
      this.manualAddress.set('');
      this.error.set('');
    });
  }

  protected loadMore(): void {
    const accountId = this.accountId();
    if (!accountId || this.loading() || this.loaded()) return;

    this.loading.set(true);
    this.observe(
      this.orders.shippingAddresses({ taken: 0, sectionSize: 6 }).pipe(
        finalize(() => {
          if (this.accountId() === accountId) this.loading.set(false);
        }),
      ),
      'Could not load previous addresses.',
      this.error,
      ({ data }) => {
        if (this.accountId() !== accountId) return;

        this.addresses.set(data);
        this.loaded.set(true);
        if (this.full() && !data.some(({ text }) => text === this.address())) {
          this.adding.set(false);
          this.address.set('');
        }
      },
    );
  }

  protected disable(saved: ShippingAddressDTO): void {
    const accountId = this.accountId();
    if (!accountId || this.removing()) return;

    const previous = this.addresses();
    const wasSelected = this.address() === saved.text;
    this.removing.set(true);
    this.addresses.set(previous.filter(({ id }) => id !== saved.id));
    if (wasSelected) this.address.set('');

    this.observe(
      this.orders.disableAddress(saved.id).pipe(
        rollbackOnFailure(() => {
          if (this.accountId() !== accountId) return;

          this.addresses.set(previous);
          if (wasSelected && !this.address()) this.address.set(saved.text);
          else if (this.full() && !previous.some(({ text }) => text === this.address())) {
            this.adding.set(false);
            this.address.set('');
          }
        }),
        finalize(() => {
          if (this.accountId() === accountId) this.removing.set(false);
        }),
      ),
      'Could not disable this address.',
      this.disableError,
    );
  }

  protected choose(address: string): void {
    this.adding.set(false);
    this.address.set(address);
  }

  protected addNew(): void {
    if (this.full() || this.showEntry()) return;

    this.adding.set(true);
    this.address.set(this.manualAddress());
  }

  protected enter(address: string): void {
    this.adding.set(true);
    this.manualAddress.set(address);
    this.address.set(address);
  }
}
