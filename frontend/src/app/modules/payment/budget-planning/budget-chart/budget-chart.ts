import { Component, computed, input } from '@angular/core';
import { DailySpendingDto } from '../../api/payment-api-types';

// What the plan had spent by the end of each day as a bar, coloured by how far into the budget it
// was, with the budget and its 80 % as lines across the chart. Each bar names its day in a tooltip.
@Component({
  selector: 'app-budget-chart',
  styleUrl: './budget-chart.scss',
  templateUrl: './budget-chart.html',
})
export class BudgetChart {
  readonly days = input.required<DailySpendingDto[]>();
  readonly amount = input.required<number>();

  // The budget line stays inside the chart even when the spending has gone over it.
  private readonly top = computed(() =>
    Math.max(this.amount(), ...this.days().map((day) => day.spentByEndOfDay)),
  );
  protected readonly budgetHeight = computed(() => this.height(this.amount()));
  protected readonly nearLimitHeight = computed(() => this.height(this.amount() * 0.8));
  protected readonly firstDay = computed(() => this.days()[0]?.day ?? '');
  protected readonly lastDay = computed(() => this.days().at(-1)?.day ?? '');

  protected height(value: number): number {
    return (100 * value) / Math.max(1, this.top());
  }

  // The same thresholds the server uses for the plan's status.
  protected isExceeded(day: DailySpendingDto): boolean {
    return day.spentByEndOfDay > this.amount();
  }

  protected isNearLimit(day: DailySpendingDto): boolean {
    return !this.isExceeded(day) && day.spentByEndOfDay * 100 >= this.amount() * 80;
  }

  protected tooltip(day: DailySpendingDto): string {
    return `${this.formatDate(day.day)}: ${day.spent} EC that day, ${day.spentByEndOfDay} EC in total`;
  }

  protected formatDate(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }
}
