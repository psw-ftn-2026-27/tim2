import { Component, input } from '@angular/core';
import { TourStatisticsMonthlyRatingDto } from '../../api/exploration-api-types';

// The average rating of each month as one bar against a scale from 0 to 5, in the order the server sends
// the months. A month without ratings keeps its place with a dash and no bar, never a 0.
@Component({
  selector: 'app-rating-chart',
  styleUrl: './rating-chart.scss',
  templateUrl: './rating-chart.html',
})
export class RatingChart {
  readonly months = input.required<TourStatisticsMonthlyRatingDto[]>();

  // The steps of the vertical scale, from the top down.
  protected readonly steps = [5, 4, 3, 2, 1, 0];

  // A rating's share of the best rating, 5: the height of a bar and the place of a scale step.
  protected height(rating: number): number {
    return (100 * rating) / 5;
  }

  // The server counts months in UTC, so the label is read in UTC too: "Nov 2025".
  protected label(month: TourStatisticsMonthlyRatingDto): string {
    return new Date(Date.UTC(month.year, month.month - 1, 1)).toLocaleDateString('en-GB', {
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }
}
