import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  FormField,
  SchemaPathTree,
  applyEach,
  form,
  min,
  required,
  validate,
} from '@angular/forms/signals';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  DurationSalesDto,
  PriceRangeDto,
  SalesAnalyticsDto,
  TourSalesDto,
} from '../../api/payment-api-types';
import { SalesChart } from '../sales-chart/sales-chart';

// The client-only model of the filter form: the period and the author's price ranges.
interface SalesFilterModel {
  from: string;
  to: string;
  ranges: PriceRangeDto[];
}

// Days are UTC calendar days, like on the server.
function daysAgo(days: number): string {
  const day = new Date();
  day.setUTCDate(day.getUTCDate() - days);
  return day.toISOString().slice(0, 10);
}

const rangeEndsBeforeItStartsError = {
  kind: 'rangeEndsBeforeItStarts',
  message: 'A range cannot end below its start.',
};

function salesFilterSchema(path: SchemaPathTree<SalesFilterModel>): void {
  required(path.from, { message: 'Start day is required.' });
  required(path.to, { message: 'End day is required.' });
  applyEach(path.ranges, (range) => {
    min(range.from, 0, { message: 'A range cannot start below 0 EC.' });
    min(range.to, 0, { message: 'A range cannot end below 0 EC.' });
    validate(range.to, ({ value, valueOf }) =>
      value() >= valueOf(range.from) ? undefined : rangeEndsBeforeItStartsError,
    );
  });
}

// Price ranges go as ranges[0].from=0&ranges[0].to=999&ranges[1].from=..., which the server binds
// to a list of PriceRangeDto.
function analyticsUrl(filter: SalesFilterModel): string {
  const params = new URLSearchParams({ from: filter.from, to: filter.to });
  filter.ranges.forEach((range, index) => {
    params.append(`ranges[${index}].from`, String(range.from));
    params.append(`ranges[${index}].to`, String(range.to));
  });
  return `/api/payment/sales-analytics?${params}`;
}

@Component({
  imports: [FormField, LoginRequired, SalesChart],
  selector: 'app-sales-analytics',
  styleUrl: './sales-analytics.scss',
  templateUrl: './sales-analytics.html',
})
export class SalesAnalytics {
  protected readonly auth = inject(Auth);

  private readonly model = signal<SalesFilterModel>({
    from: daysAgo(29),
    to: daysAgo(0),
    ranges: [
      { from: 0, to: 999 },
      { from: 1000, to: 1999 },
      { from: 2000, to: 100000 },
    ],
  });

  protected readonly form = form(this.model, salesFilterSchema);

  // The analytics load for the filter last shown, not on every keystroke in the form.
  private readonly shownFilter = signal<SalesFilterModel>(this.model());
  protected readonly selectedDay = signal<string | null>(null);

  protected readonly analytics = httpResource<SalesAnalyticsDto>(() =>
    analyticsUrl(this.shownFilter()),
  );

  protected readonly dayTours = httpResource<TourSalesDto[]>(() => {
    const day = this.selectedDay();
    return day === null ? undefined : `/api/payment/sales-analytics/days/${day}`;
  });

  protected show(event: Event): void {
    event.preventDefault();
    if (this.form().invalid()) {
      return;
    }
    this.selectedDay.set(null);
    this.shownFilter.set(this.model());
  }

  protected addRange(): void {
    this.model.update((filter) => ({ ...filter, ranges: [...filter.ranges, { from: 0, to: 0 }] }));
  }

  protected removeRange(index: number): void {
    this.model.update((filter) => ({
      ...filter,
      ranges: filter.ranges.filter((_, rangeIndex) => rangeIndex !== index),
    }));
  }

  protected errorMessage(): string {
    return serverMessage(this.analytics.error(), 'Could not load the sales analytics.');
  }

  protected durationLabel(group: DurationSalesDto): string {
    if (group.maxMinutes === null) {
      return `${group.minMinutes / 60} h or more`;
    }
    if (group.minMinutes === 0) {
      return `Under ${group.maxMinutes / 60} h`;
    }
    return `${group.minMinutes / 60} to ${group.maxMinutes / 60} h`;
  }

  protected dayLabel(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }
}
