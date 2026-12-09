import { Component, input, output } from '@angular/core';
import { TourStatisticsKeyPointDto } from '../../api/exploration-api-types';

// Written with one decimal; the page uses it for the names on the map too.
export function formatPercentage(percentage: number): string {
  return `${percentage.toFixed(1)}%`;
}

@Component({
  selector: 'app-key-point-statistics-table',
  styleUrl: './key-point-statistics-table.scss',
  templateUrl: './key-point-statistics-table.html',
})
export class KeyPointStatisticsTable {
  readonly keyPoints = input.required<TourStatisticsKeyPointDto[]>();
  readonly selectedKeyPointId = input<string | null>(null);

  readonly selected = output<string>();

  protected readonly formatPercentage = formatPercentage;

  // The colour band of an arrival percentage; the legend above the table names the same limits.
  protected band(percentage: number): string {
    if (percentage >= 75) {
      return 'high';
    }
    if (percentage >= 40) {
      return 'medium';
    }
    return 'low';
  }
}
