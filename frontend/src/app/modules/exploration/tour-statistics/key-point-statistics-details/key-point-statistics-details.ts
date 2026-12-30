import { Component, computed, input } from '@angular/core';
import { TourStatisticsKeyPointDto } from '../../api/exploration-api-types';
import { formatPercentage } from '../key-point-statistics-table/key-point-statistics-table';

// The one duration format of the module: days and hours from a day on, hours and minutes below a
// day, minutes below an hour. The statistics pass withSeconds, because the time between two key
// points is often under a minute; there seconds are shown below an hour.
export function formatDuration(seconds: number, withSeconds = false): string {
  const total = withSeconds ? Math.round(seconds) : Math.round(seconds / 60) * 60;
  const days = Math.floor(total / 86400);
  const hours = Math.floor((total % 86400) / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const rest = total % 60;
  if (days > 0) {
    return `${days} d ${hours} h`;
  }
  if (hours > 0) {
    return `${hours} h ${minutes} min`;
  }
  if (!withSeconds) {
    return `${minutes} min`;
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
    return seconds === null ? null : formatDuration(seconds, true);
  });
}
