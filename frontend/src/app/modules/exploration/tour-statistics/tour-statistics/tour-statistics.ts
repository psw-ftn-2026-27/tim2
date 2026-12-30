import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MapLocation, MapTone, MapView } from '../../../../shared/map/map';
import { TourStatisticsDto } from '../../api/exploration-api-types';
import {
  KeyPointStatisticsDetails,
  formatDuration,
} from '../key-point-statistics-details/key-point-statistics-details';
import {
  KeyPointStatisticsTable,
  formatPercentage,
} from '../key-point-statistics-table/key-point-statistics-table';
import { RatingChart } from '../rating-chart/rating-chart';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

// The colour band of an arrival percentage; the legend next to the map names the same limits.
function arrivalTone(percentage: number): MapTone {
  if (percentage >= 75) {
    return 'high';
  }
  if (percentage >= 40) {
    return 'medium';
  }
  return 'low';
}

@Component({
  imports: [
    KeyPointStatisticsDetails,
    KeyPointStatisticsTable,
    LoginRequired,
    MapView,
    RatingChart,
    RouterLink,
  ],
  selector: 'app-tour-statistics',
  styleUrl: './tour-statistics.scss',
  templateUrl: './tour-statistics.html',
})
export class TourStatistics {
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly statistics = httpResource<TourStatisticsDto>(
    () => `/api/exploration/tours/${this.id()}/statistics`,
  );

  // The server answers 404 for a tour that does not exist or belongs to another author.
  protected readonly notFound = computed(() => {
    const error = this.statistics.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  // Each pin carries its order number and is coloured by the band of its arrivals; the mouse over
  // it shows the name, the arrivals and whether sessions are most often abandoned after it.
  protected readonly keyPointLocations = computed<MapLocation[]>(() => {
    const keyPoints = this.statistics.hasValue() ? this.statistics.value().keyPoints : [];
    return keyPoints.map((keyPoint) => ({
      id: keyPoint.id,
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      label: `${keyPoint.order}`,
      tone:
        keyPoint.arrivalPercentage === null ? undefined : arrivalTone(keyPoint.arrivalPercentage),
      name:
        (keyPoint.arrivalPercentage === null
          ? `${keyPoint.name}: not enough data yet`
          : `${keyPoint.name}: ${formatPercentage(keyPoint.arrivalPercentage)} arrived`) +
        (keyPoint.isMostCommonAbandonmentPoint ? ', most often abandoned after' : ''),
    }));
  });

  // Null while there is no completed session, so the template shows a message instead.
  protected readonly averageCompletion = computed(() => {
    const seconds = this.statistics.hasValue() ? this.statistics.value().averageCompletionSeconds : null;
    return seconds === null ? null : formatDuration(seconds, true);
  });

  // Every key point tied for the most abandonments, named above the map.
  protected readonly abandonmentPoints = computed(() =>
    this.statistics.hasValue()
      ? this.statistics.value().keyPoints.filter((keyPoint) => keyPoint.isMostCommonAbandonmentPoint)
      : [],
  );

  protected readonly noAbandonmentPoint = computed(
    () =>
      this.statistics.hasValue() &&
      this.statistics.value().keyPoints.length > 0 &&
      !this.statistics.value().keyPoints.some((keyPoint) => keyPoint.isMostCommonAbandonmentPoint),
  );

  // The map is the main view; the table repeats it as text and stays closed until asked for.
  protected readonly tableOpen = signal(false);

  // Choosing a row or a pin only picks a key point from the loaded statistics; nothing is sent to
  // the server.
  protected readonly selectedKeyPointId = signal<string | null>(null);

  protected readonly selectedKeyPoint = computed(() => {
    const keyPoints = this.statistics.hasValue() ? this.statistics.value().keyPoints : [];
    return keyPoints.find((keyPoint) => keyPoint.id === this.selectedKeyPointId()) ?? null;
  });
}
