import { Component, computed, input } from '@angular/core';
import { ZoneDetailsDto } from '../../api/exploration-api-types';

// The details of one zone: its searches, its coverage by a tour when there is one, the most common
// filters and the searches in every week.
@Component({
  selector: 'app-zone-details',
  styleUrl: './zone-details.scss',
  templateUrl: './zone-details.html',
})
export class ZoneDetails {
  readonly details = input.required<ZoneDetailsDto>();

  // The longest bar is the busiest week; a period without searches draws no bars at all.
  private readonly busiestWeekCount = computed(() =>
    Math.max(0, ...this.details().weeks.map((week) => week.searchCount)),
  );

  protected barWidth(searchCount: number): number {
    const busiest = this.busiestWeekCount();
    return busiest === 0 ? 0 : (searchCount / busiest) * 100;
  }

  // The server sends the Monday of the week as yyyy-MM-dd; it is shown as that date, not converted.
  protected formatWeek(weekStart: string): string {
    return new Date(`${weekStart}T00:00:00Z`).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }

  // The server sends the moment of the first publication in UTC; it is shown as that day in UTC.
  protected formatDate(moment: string): string {
    return new Date(moment).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }
}
