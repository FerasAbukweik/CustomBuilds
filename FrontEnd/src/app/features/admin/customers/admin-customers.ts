import { LoadingIndicator } from '../../../shared/components/loading-indicator/loading-indicator';
import { ControllerPreview } from '../../../shared/components/controller-preview/controller-preview';
import { Visable } from '../../../shared/directives/visable/visable';
import { CustomerProfile } from './components/customer-profile/customer-profile';
import { OrderStatus } from '../../../core/models/order-status';
import { AuthService } from '../../../core/services/data/auth.service';
import { injectViewRequest } from '../../../core/utils/view-request';
import { CustomersDataService } from '../../../core/services/data/customers-data.service';
import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  effect,
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { orderStatusText } from '../../../core/utils/order-tracking.data';
import { downloadCsv } from '../shared/utils/download-orders-csv';

@Component({
  providers: [CustomersDataService],
  selector: 'cb-admin-customers',
  imports: [LoadingIndicator, ControllerPreview, CustomerProfile, CurrencyPipe, DatePipe, RouterLink, Visable],
  templateUrl: './admin-customers.html',
})
export class AdminCustomers {
  private readonly observe = injectViewRequest();
  private readonly injector = inject(Injector);
  private readonly backButton = viewChild<ElementRef<HTMLButtonElement>>('backButton');
  private readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('search');
  protected readonly data = inject(CustomersDataService);
  private readonly records = this.data.records;
  private readonly orders = this.data.orders;
  readonly error = signal('');
  protected readonly historyError = signal('');
  protected readonly loadingHistory = this.data.loadingHistory;

  constructor() {
    const auth = inject(AuthService);
    effect((onCleanup) => {
      const sub = this.observe(
        this.data.load(auth.isAdmin()),
        'Could not load customers.',
        this.error,
      );
      onCleanup(() => sub.unsubscribe());
    });
    effect((onCleanup) => {
      const sub = this.observe(
        this.data.loadHistory(this.selectedId()),
        'Could not load the order history.',
        this.historyError,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected readonly OrderStatus = OrderStatus;
  protected readonly orderStatusText = orderStatusText;
  protected readonly query = signal('');
  protected readonly filters = ['All accounts', 'Active orders', 'Zero orders'] as const;
  protected readonly filter = signal<(typeof this.filters)[number]>('All accounts');
  protected readonly historyFilters = ['All', 'In progress', 'Delivered'] as const;
  protected readonly historyFilter = signal<(typeof this.historyFilters)[number]>('All');
  protected readonly detailOpen = signal(false);
  protected readonly count = computed(() => this.records().length);

  protected readonly customers = computed(() => {
    return this.records().map((customer) => {
      return {
        ...customer,
        initials: customer.name
          .split(' ')
          .map((name) => name[0])
          .join(''),
      };
    });
  });
  protected readonly filtered = computed(() => {
    const query = this.query().trim().toLowerCase();
    const filter = this.filter();

    return this.customers().filter(
      (customer) =>
        (filter !== 'Active orders' || customer.activeOrders > 0) &&
        (filter !== 'Zero orders' || customer.orderIds.length === 0) &&
        [customer.name, customer.email, ...customer.orderIds].some((value) =>
          value.toLowerCase().includes(query),
        ),
    );
  });
  protected readonly selectedId = linkedSignal({
    source: this.filtered,
    computation: (customers, previous): string | undefined =>
      customers.find(({ id }) => id === previous?.value)?.id ?? customers[0]?.id,
  });
  protected readonly selected = computed(() =>
    this.filtered().find((customer) => customer.id === this.selectedId()),
  );
  protected readonly history = computed(() => {
    const filter = this.historyFilter();
    return this.orders().filter(
      ({ stage }) =>
        filter === 'All' ||
        (filter === 'Delivered' ? stage === OrderStatus.Delivered : stage < OrderStatus.Delivered),
    );
  });

  protected loadMore(): void {
    this.observe(this.data.load(true, true), 'Could not load customers.', this.error);
  }

  protected loadMoreHistory(): void {
    this.observe(this.data.loadHistory(this.selectedId(), true), 'Could not load the order history.', this.historyError);
  }

  protected selectCustomer(id: string): void {
    this.selectedId.set(id);
    this.historyFilter.set('All');
    this.detailOpen.set(true);
    afterNextRender(
      () => {
        const back = this.backButton()?.nativeElement;
        if (back?.getClientRects().length) back.focus();
      },
      { injector: this.injector },
    );
  }

  protected showDirectory(): void {
    this.detailOpen.set(false);
    afterNextRender(() => this.searchInput()?.nativeElement.focus(), { injector: this.injector });
  }

  protected exportCustomers(): void {
    downloadCsv(
      this.filtered().map(({ id, name, email, orderIds, total }) => [
        id,
        name,
        name,
        email,
        orderIds.length,
        total,
      ]),
      'custombuilds-customers.csv',
      ['Customer ID', 'Name', 'Username', 'Email', 'Orders', 'Total JOD'],
    );
  }
}
