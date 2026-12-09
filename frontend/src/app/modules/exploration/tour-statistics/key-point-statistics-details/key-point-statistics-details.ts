import { Component, computed, input } from '@angular/core';
import { TourStatisticsKeyPointDto } from '../../api/exploration-api-types';
import { formatPercentage } from '../key-point-statistics-table/key-point-statistics-table';

// The server sends durations in seconds; the page uses it for the average completed session too.
export function formatDuration(seconds: number): string {
  const total = Math.round(seconds);
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const rest = total % 60;
  if (hours > 0) {
    return `${hours} h ${minutes} min`;
  }
  if (minutes > 0) {
    return `${minutes} min ${rest} s`;
  }
  return `${rest} s`;
}

@Component({
  selector: 'app-key-point-statistics-details',
  styleUrl: './key-point-statistics-details.scss',
  templateUrl: './key-point-statistics-details.html',
})
export class KeyPointStatisticsDetails {
  readonly keyPoint = input.required<TourStatisticsKeyPointDto>();

  // The first key point is timed from the start of the session.
  protected readonly timedFrom = computed(() =>
    this.keyPoint().order === 1 ? 'the start of the session' : 'the previous key point',
  );

  // Null while there is not enough data, so the template shows a message instead.
  protected readonly arrived = computed(() => {
    const percentage = this.keyPoint().arrivalPercentage;
    return percentage === null ? null : formatPercentage(percentage);
  });

  protected readonly averageTime = computed(() => {
    const seconds = this.keyPoint().averageSecondsFromPreviousKeyPoint;
    return seconds === null ? null : formatDuration(seconds);
  });
}
