import { Component, input, signal, computed } from '@angular/core';
import { CurrencyPipe } from '@angular/common';

@Component({
  selector: 'cb-sales-chart',
  imports: [CurrencyPipe],
  templateUrl: './sales-chart.html',
})
export class SalesChart {
  readonly period = input.required<{
    label: string;
    days: { label: string; sales: number; units: number }[];
  }>();

  protected readonly modes = ['Sales', 'Units'] as const;
  protected readonly mode = signal<(typeof this.modes)[number]>('Sales');
  protected readonly chart = computed(() => {
    const metric = this.mode() === 'Sales' ? 'sales' : 'units';
    const days = this.period().days;
    const max = Math.max(1, ...days.map((day) => day[metric]));

    return days.map((day) => ({
      label: day.label,
      value: day[metric],
      height: (day[metric] * 100) / max,
    }));
  });
}
