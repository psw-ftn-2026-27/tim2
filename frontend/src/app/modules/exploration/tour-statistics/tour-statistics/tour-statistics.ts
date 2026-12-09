import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { TourStatisticsDto } from '../../api/exploration-api-types';
import {
  KeyPointStatisticsDetails,
  formatDuration,
} from '../key-point-statistics-details/key-point-statistics-details';
import {
  KeyPointStatisticsTable,
  formatPercentage,
} from '../key-point-statistics-table/key-point-statistics-table';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

@Component({
  imports: [KeyPointStatisticsDetails, KeyPointStatisticsTable, LoginRequired, MapView, RouterLink],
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

  // Each pin carries its order number; the mouse over it shows the name and the arrivals.
  protected readonly keyPointLocations = computed<MapLocation[]>(() => {
    const keyPoints = this.statistics.hasValue() ? this.statistics.value().keyPoints : [];
    return keyPoints.map((keyPoint) => ({
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      label: `${keyPoint.order}`,
      name:
        keyPoint.arrivalPercentage === null
          ? `${keyPoint.name}: not enough data yet`
          : `${keyPoint.name}: ${formatPercentage(keyPoint.arrivalPercentage)} arrived`,
    }));
  });

  // Null while there is no completed session, so the template shows a message instead.
  protected readonly averageCompletion = computed(() => {
    const seconds = this.statistics.hasValue() ? this.statistics.value().averageCompletionSeconds : null;
    return seconds === null ? null : formatDuration(seconds);
  });

  protected readonly noAbandonmentPoint = computed(
    () =>
      this.statistics.hasValue() &&
      this.statistics.value().keyPoints.length > 0 &&
      !this.statistics.value().keyPoints.some((keyPoint) => keyPoint.isMostCommonAbandonmentPoint),
  );

  // Choosing a row only picks a key point from the loaded statistics; nothing is sent to the server.
  protected readonly selectedKeyPointId = signal<string | null>(null);

  protected readonly selectedKeyPoint = computed(() => {
    const keyPoints = this.statistics.hasValue() ? this.statistics.value().keyPoints : [];
    return keyPoints.find((keyPoint) => keyPoint.id === this.selectedKeyPointId()) ?? null;
  });
}
