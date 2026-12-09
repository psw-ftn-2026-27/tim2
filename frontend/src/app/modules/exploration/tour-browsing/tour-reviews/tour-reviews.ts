import { Component, input, output, signal } from '@angular/core';
import { PageResult } from '../../../../shared/api/page-result';
import { TourReviewDto, TourReviewStatisticsDto } from '../../api/exploration-api-types';

// Statistics and the list load separately, so each comes with its own loading and error state
// and a failure of one never hides the other.
@Component({
  selector: 'app-tour-reviews',
  styleUrl: './tour-reviews.scss',
  templateUrl: './tour-reviews.html',
})
export class TourReviews {
  readonly statistics = input.required<TourReviewStatisticsDto | null>();
  readonly statisticsLoading = input.required<boolean>();
  readonly statisticsFailed = input.required<boolean>();

  readonly reviews = input.required<PageResult<TourReviewDto> | null>();
  readonly reviewsLoading = input.required<boolean>();
  readonly reviewsFailed = input.required<boolean>();

  readonly page = input.required<number>();
  readonly isFirstPage = input.required<boolean>();
  readonly isLastPage = input.required<boolean>();

  readonly previousPage = output();
  readonly nextPage = output();

  // The count for each rating is shown only to whoever asks for it, so the section stays short.
  protected readonly breakdownOpen = signal(false);

  protected toggleBreakdown(): void {
    this.breakdownOpen.update((open) => !open);
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }
}
