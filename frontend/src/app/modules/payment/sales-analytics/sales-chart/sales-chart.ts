import { Component, computed, input, output } from '@angular/core';
import { DailySalesDto } from '../../api/payment-api-types';

// Earnings and refunds per day as pairs of bars. Each series is scaled to its own largest day,
// so a day with few refunds still shows a visible bar next to large earnings.
@Component({
  selector: 'app-sales-chart',
  styleUrl: './sales-chart.scss',
  templateUrl: './sales-chart.html',
})
export class SalesChart {
  readonly days = input.required<DailySalesDto[]>();
  readonly selectedDay = input<string | null>(null);

  readonly dayPicked = output<string>();

  private readonly maxEarnings = computed(() =>
    Math.max(1, ...this.days().map((day) => day.earnings)),
  );
  private readonly maxRefunds = computed(() =>
    Math.max(1, ...this.days().map((day) => day.refundsCount)),
  );

  protected earningsHeight(day: DailySalesDto): number {
    return (100 * day.earnings) / this.maxEarnings();
  }

  protected refundsHeight(day: DailySalesDto): number {
    return (100 * day.refundsCount) / this.maxRefunds();
  }

  protected label(day: DailySalesDto): string {
    return new Date(day.day).toLocaleDateString('en-GB', {
      day: '2-digit',
      month: '2-digit',
      timeZone: 'UTC',
    });
  }

  protected description(day: DailySalesDto): string {
    return `${this.label(day)}: ${day.earnings} EC from ${day.salesCount} sales, ${day.refundsCount} refunds`;
  }
}
