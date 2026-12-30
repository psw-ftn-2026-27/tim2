import { Component, computed, input } from '@angular/core';
import { TourSessionStatisticsDto } from '../../api/exploration-api-types';
import { formatDuration } from '../../tour-statistics/key-point-statistics-details/key-point-statistics-details';

// The figures of all the tourist's sessions; the page reads them once, apart from the paged list.
@Component({
  selector: 'app-session-statistics',
  styleUrl: './session-statistics.scss',
  templateUrl: './session-statistics.html',
})
export class SessionStatistics {
  readonly statistics = input.required<TourSessionStatisticsDto>();

  // Without completed sessions the server sends no average, so a zero never looks like a real value.
  protected readonly averageDuration = computed(() => {
    const seconds = this.statistics().averageCompletionSeconds;
    return seconds === null ? null : formatDuration(seconds);
  });
}
