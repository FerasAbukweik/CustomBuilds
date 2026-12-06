import { LoadingIndicator } from '../../../shared/components/loading-indicator/loading-indicator';
import { FulfillmentDrawer } from './components/fulfillment-drawer/fulfillment-drawer';
import { ControllerPreview } from '../../../shared/components/controller-preview/controller-preview';
import { OrderStatus } from '../../../core/models/order-status';
import { injectViewRequest } from '../../../core/utils/view-request';
import { timer, finalize } from 'rxjs';
import { FulfillmentDataService } from '../../../core/services/data/fulfillment-data.service';
import { NotificationService } from '../../../core/services/local/notification.service';
import type { AdminOrderFiltersDTO } from '../../../core/dtos/orders/admin-order-filters.dto';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { OrdersService } from '../../../core/services/data/orders.service';
import type { FulfillmentDTO } from '../../../core/dtos/orders/fulfillment.dto';
import { apiError } from '../../../core/utils/api-error';
import { downloadOrdersCsv } from '../shared/utils/download-orders-csv';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { orderStatuses, orderStatusText } from '../../../core/utils/order-tracking.data';
import { Visable } from '../../../shared/directives/visable/visable';

@Component({
  providers: [FulfillmentDataService],
  selector: 'cb-admin-orders',
  imports: [LoadingIndicator, ControllerPreview, FulfillmentDrawer, CurrencyPipe, DatePipe, Visable],
  templateUrl: './admin-orders.html',
})
export class AdminOrders {
  private readonly observe = injectViewRequest();
  private readonly notifications = inject(NotificationService);
  private readonly route = inject(ActivatedRoute);
  private readonly fulfillment = inject(OrdersService);

  protected readonly OrderStatus = OrderStatus;
  protected readonly orderStatusText = orderStatusText;
  protected readonly orderStatuses = orderStatuses;
  protected readonly stageFilter = signal<OrderStatus | null>(null);
  protected readonly query = signal('');
  protected readonly fromDate = signal('');
  protected readonly selectedId = signal<string | null>(null);
  private readonly data = inject(FulfillmentDataService);
  protected readonly orders = this.data.orders;
  private readonly openedOrder = this.data.openedOrder;
  private readonly totals = this.data.totals;
  private readonly filters = computed<AdminOrderFiltersDTO>(() => ({
    status: this.stageFilter() ?? undefined,
    fromDate: this.fromDate() || undefined,
    search: this.query().trim() || undefined,
  }));
  protected readonly selected = computed(() => {
    const id = this.selectedId();
    const opened = this.openedOrder();
    return (
      this.orders().find((order) => order.id === id) ?? (opened?.id === id ? opened : undefined)
    );
  });
  protected readonly stageCounts = computed(
    () => new Map(this.totals().map((row) => [row.stage, row.count])),
  );
  protected readonly count = computed(() => this.totals().reduce((sum, row) => sum + row.count, 0));
  protected readonly queueTotal = computed(() =>
    this.totals()
      .filter((row) => row.stage < OrderStatus.Shipped)
      .reduce((total, row) => total + row.total, 0),
  );

  protected readonly visibleOrders = computed(() =>
    this.orders().filter((row) => this.stageFilter() === null || row.stage === this.stageFilter()),
  );
  protected readonly loadingError = signal('');
  protected readonly actionError = signal('');
  protected readonly loadingPage = this.data.loadingPage;
  protected readonly remaining = this.data.remaining;
  protected readonly loaded = this.data.loaded;
  protected readonly listError = signal('');
  private readonly appliedFilters = signal<AdminOrderFiltersDTO>({});
  protected readonly applyingFilters = signal(true);
  private readonly pending = signal(false);

  constructor() {
    const { order, stage } = this.route.snapshot.queryParams;
    if (stage === 'placed') this.stageFilter.set(OrderStatus.Placed);
    if (typeof order === 'string') void this.openLinkedOrder(order);
    this.observe(this.data.loadTotals(), 'Could not load fulfillment totals.', this.loadingError);

    effect((onCleanup) => {
      const filters = this.filters();
      this.applyingFilters.set(true);
      const sub = timer(150).subscribe(() => {
        this.appliedFilters.set(filters);
        this.listError.set('');
        this.data.reset();
        this.applyingFilters.set(false);
      });
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected loadMore() {
    this.observe(
      this.data.loadMore(this.appliedFilters()),
      'Could not load orders.',
      this.listError,
    );
  }

  private openLinkedOrder(id: string): void {
    this.fulfillment.adminOrdersPage({ taken: 0, sectionSize: 1 }, { orderId: id }).subscribe({
      next: ({ data }) => {
        if (data[0] && !this.selectedId()) {
          this.openedOrder.set(data[0]);
          this.openOrder(id);
        }
      },
      error: (error) => {
        this.loadingError.set(apiError(error, 'Could not load the requested order.'));
      },
    });
  }

  protected openOrder(id: string): void {
    const order = this.orders().find((item) => item.id === id);
    if (order) this.openedOrder.set(order);
    this.selectedId.set(id);
  }

  protected changeStage(
    stage: OrderStatus,
    shipment?: Pick<FulfillmentDTO, 'carrier' | 'trackingNumber'>,
  ): void {
    const current = this.selected();
    if (!current || this.pending() || stage !== current.stage + 1) return;

    this.pending.set(true);
    this.actionError.set('');

    const change = {
      stage,
      carrier: shipment?.carrier ?? current.carrier,
      trackingNumber: shipment?.trackingNumber ?? current.trackingNumber,
    };
    this.data
      .advance(current, change, this.stageFilter)
      .pipe(
        finalize(() => {
          this.pending.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.notifications.show('Order status updated');
        },
        error: (error) => {
          this.actionError.set(
            this.notifications.showError(error, 'Could not update fulfillment.'),
          );
        },
      });
  }

  protected exportOrders(): void {
    this.fulfillment.exportAdminOrders(this.filters()).subscribe({
      next: (orders) => {
        downloadOrdersCsv(
          orders.map((order) => [
            order.id,
            order.customer?.name,
            orderStatusText[order.stage].label,
            order.total,
            order.placedAt,
          ]),
          'custombuilds-orders.csv',
        );
      },
      error: (error) => {
        this.loadingError.set(apiError(error, 'Could not export orders.'));
      },
    });
  }
}
