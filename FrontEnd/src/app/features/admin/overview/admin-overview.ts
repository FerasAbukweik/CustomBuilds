import { ControllerPreview } from '../../../shared/components/controller-preview/controller-preview';
import { SalesChart } from './components/sales-chart/sales-chart';
import { OrderStatus } from '../../../core/models/order-status';
import { injectViewRequest } from '../../../core/utils/view-request';
import { OverviewDataService } from '../../../core/services/data/overview-data.service';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { downloadOrdersCsv } from '../shared/utils/download-orders-csv';
import { effect, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { orderStatuses, orderStatusText } from '../../../core/utils/order-tracking.data';

@Component({
  providers: [OverviewDataService],
  selector: 'cb-admin-overview',
  imports: [ControllerPreview, SalesChart, CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './admin-overview.html',
})
export class AdminOverview {
  private readonly observe = injectViewRequest();
  private readonly data = inject(OverviewDataService);
  private readonly overview = this.data.overview;
  private readonly recent = this.data.recent;
  private readonly metricsError = signal('');
  private readonly stockError = signal('');
  private readonly recentError = signal('');
  protected readonly loadingErrors = computed(() =>
    [this.metricsError(), this.stockError(), this.recentError()].filter(Boolean),
  );
  protected readonly lowStock = this.data.lowStock;
  protected readonly lowStockCount = this.data.lowStockCount;
  protected readonly periods = ['Last 7 days', 'Previous 7 days'];
  protected readonly queued = computed(() => this.overview().queued);

  constructor() {
    this.observe(this.data.loadOverview(), 'Could not load order metrics.', this.metricsError);
    this.observe(this.data.loadStock(), 'Could not load low-stock options.', this.stockError);

    effect((onCleanup) => {
      const sub = this.observe(
        this.data.loadRecent(this.filter()),
        'Could not load recent orders.',
        this.recentError,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected readonly periodIndex = signal(0);
  protected readonly period = computed(() => {
    const offset = this.periodIndex() * 7;
    const date = new Date();
    date.setHours(0, 0, 0, 0);
    date.setDate(date.getDate() - offset - 6);
    const days = Array.from({ length: 7 }, (_, index) => {
      const start = new Date(date);
      start.setDate(start.getDate() + index);
      const end = new Date(start);
      end.setDate(end.getDate() + 1);
      const orders = this.overview().metrics.filter((order) => {
        const placed = new Date(order.placedAt);
        return placed >= start && placed < end;
      });

      return {
        label: start.toLocaleDateString('en', { weekday: 'short' }),
        sales: orders.reduce((sum, order) => sum + order.total, 0),
        units: orders.reduce((sum, order) => sum + order.units, 0),
      };
    });

    return { label: this.periods[this.periodIndex()], days };
  });
  protected readonly sales = computed(() =>
    this.period().days.reduce((sum, day) => sum + day.sales, 0),
  );
  protected readonly orderStatusText = orderStatusText;
  protected readonly filters = [undefined, ...orderStatuses];
  protected readonly filter = signal<OrderStatus | undefined>(undefined);
  protected readonly orders = computed(() =>
    this.recent().map((order) => ({
      id: order.id,
      customer: order.customer?.name ?? 'Account unavailable',
      item: order.items[0],
      total: order.total,
      date: order.placedAt,
      status: orderStatusText[order.stage].label,
    })),
  );

  protected openQueue(section: HTMLElement): void {
    this.filter.set(OrderStatus.Placed);
    section.scrollIntoView({ block: 'start' });
    section.focus({ preventScroll: true });
  }

  protected exportOrders(): void {
    const rows = this.orders().map((order) => [
      order.id,
      order.customer,
      order.status,
      order.total,
      order.date,
    ]);
    downloadOrdersCsv(rows, 'custombuilds-recent-orders.csv');
  }
}
