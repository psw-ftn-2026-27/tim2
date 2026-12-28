import { Component, computed, input } from '@angular/core';
import { DailyPriceDto, PriceHistoryDto } from '../../api/payment-api-types';

// The price of each day as a bar, days on a discount in their own colour, and the user's price
// as a line across the whole chart.
@Component({
  selector: 'app-price-chart',
  styleUrl: './price-chart.scss',
  templateUrl: './price-chart.html',
})
export class PriceChart {
  readonly history = input.required<PriceHistoryDto>();

  private readonly maxPrice = computed(() =>
    Math.max(1, ...this.history().days.map((day) => day.price)),
  );
  // A target above every bar stays at the top edge instead of leaving the chart.
  protected readonly targetHeight = computed(() =>
    Math.min(100, this.height(this.history().targetPrice)),
  );
  protected readonly firstDay = computed(() => this.history().days[0]?.day ?? '');
  protected readonly lastDay = computed(() => this.history().days.at(-1)?.day ?? '');

  protected height(price: number): number {
    return (100 * price) / this.maxPrice();
  }

  // Days are written as yyyy-MM-dd, so comparing them as text compares them in time.
  protected isDiscounted(day: DailyPriceDto): boolean {
    return this.history().discountedPeriods.some(
      (period) => period.from <= day.day && day.day <= period.to,
    );
  }

  protected formatDate(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }
}
