import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { ImageUpload } from '../../../../shared/image-upload/image-upload';
import { Images } from '../../../../shared/images/images';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  TourDetailsDto,
  TourReviewDto,
  TourReviewSortDto,
  TourReviewStatisticsDto,
} from '../../api/exploration-api-types';
import { MyReviewCard } from '../my-review-card/my-review-card';
import { TourBrowsing } from '../tour-browsing';
import { TourReviews } from '../tour-reviews/tour-reviews';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

interface ReviewFormModel {
  rating: number | null;
  comment: string;
  imageUrls: string[];
}

const EMPTY_REVIEW: ReviewFormModel = {
  rating: null,
  comment: '',
  imageUrls: [],
};

const wholeRatingError = { kind: 'wholeNumber', message: 'Rating must be a whole number.' };

const reviewPageSize = 10;

// The one sort select offers four orders; each one is a sort field and a direction for the server.
type ReviewOrder = 'newest' | 'oldest' | 'highest' | 'lowest';

const reviewOrders: Record<ReviewOrder, TourReviewSortDto> = {
  newest: { sortBy: 'CreatedAt', direction: 'Descending' },
  oldest: { sortBy: 'CreatedAt', direction: 'Ascending' },
  highest: { sortBy: 'Rating', direction: 'Descending' },
  lowest: { sortBy: 'Rating', direction: 'Ascending' },
};

@Component({
  imports: [FormField, ImageUpload, LoginRequired, MapView, MyReviewCard, RouterLink, TourReviews],
  selector: 'app-tour-details',
  styleUrl: './tour-details.scss',
  templateUrl: './tour-details.html',
})
export class TourDetails {
  protected readonly auth = inject(Auth);

  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly images = inject(Images);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly tour = httpResource<TourDetailsDto>(
    () => `/api/exploration/tours/${this.id()}`,
  );

  // The server answers 404 for a tour that does not exist, is a draft, or is archived and not bought.
  protected readonly notFound = computed(() => {
    const error = this.tour.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  // The buyer and the author see every key point with the path; everyone else sees only the public ones.
  protected readonly fullView = computed(
    () => this.tour.hasValue() && (this.tour.value().isPurchased || this.tour.value().isOwnTour),
  );

  protected readonly keyPointLocations = computed<MapLocation[]>(() => {
    if (!this.tour.hasValue()) {
      return [];
    }
    return this.tour.value().keyPoints.map((keyPoint) => ({
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      name: keyPoint.name,
    }));
  });

  // The server answers 204 while the user has no position, which arrives here as null.
  protected readonly position = httpResource<UserPositionDto | null>(() => '/api/positions/mine');

  // The link to set the position helps only when the position is what is missing.
  protected readonly positionMissing = computed(
    () => this.position.hasValue() && this.position.value() === null,
  );

  protected readonly startError = signal<string | null>(null);

  // Only a buyer has a review section, so the review is asked for only once the tour says it is
  // bought. The server answers 204 while the buyer has no review, which arrives here as null.
  protected readonly review = httpResource<TourReviewDto | null>(() =>
    this.tour.hasValue() && this.tour.value().isPurchased
      ? `/api/exploration/tours/${this.id()}/reviews/mine`
      : undefined,
  );

  // Writing and editing share one form; whether it writes or edits depends on whether a
  // review already exists.
  protected readonly reviewFormOpen = signal(false);
  protected readonly reviewSaving = signal(false);
  protected readonly reviewError = signal<string | null>(null);

  private readonly reviewModel = signal<ReviewFormModel>({ ...EMPTY_REVIEW });

  protected readonly reviewForm = form(this.reviewModel, (path) => {
    required(path.rating, { message: 'Rating is required.' });
    min(path.rating, 1, { message: 'Rating must be at least 1.' });
    max(path.rating, 5, { message: 'Rating must be at most 5.' });
    validate(path.rating, ({ value }) =>
      value() === null || Number.isInteger(value()) ? undefined : wholeRatingError,
    );
    required(path.comment, { message: 'Comment is required.' });
  });

  // Everyone who can open the tour sees its reviews, so both are asked for once the tour has
  // loaded; a tour the user may not see (404) asks for neither.
  protected readonly reviewStatistics = httpResource<TourReviewStatisticsDto>(() =>
    this.tour.hasValue() ? `/api/exploration/tours/${this.id()}/reviews/statistics` : undefined,
  );

  private readonly reviewSort = signal<{ order: ReviewOrder }>({ order: 'newest' });

  protected readonly reviewSortForm = form(this.reviewSort);

  protected readonly reviewPage = signal(1);

  // Only the list depends on the sort and the page, so changing them leaves the statistics alone.
  protected readonly reviews = httpResource<PageResult<TourReviewDto>>(() => {
    if (!this.tour.hasValue()) {
      return undefined;
    }
    const sort = reviewOrders[this.reviewSort().order];
    const params = new URLSearchParams();
    params.append('sortBy', sort.sortBy);
    params.append('direction', sort.direction);
    params.append('page', String(this.reviewPage()));
    params.append('pageSize', String(reviewPageSize));
    return `/api/exploration/tours/${this.id()}/reviews?${params.toString()}`;
  });

  protected readonly isFirstReviewPage = computed(() => this.reviewPage() === 1);

  protected readonly isLastReviewPage = computed(
    () => this.reviewPage() * reviewPageSize >= (this.reviews.value()?.totalCount ?? 0),
  );

  protected readonly imagePending = signal(false);
  protected readonly imageError = signal<string | null>(null);
  protected readonly uploadedUrl = signal<string | null>(null);

  // Starting a tour that is already active resumes it, so the same click leads to the same page.
  // "Start new tour" runs the same command: the new session becomes the latest one, so the
  // abandoned session can no longer be resumed.
  protected async start(): Promise<void> {
    this.startError.set(null);
    try {
      await this.tourBrowsing.startTour(this.id());
      await this.router.navigate(['/exploration/tours', this.id(), 'run']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Could not start the tour.'));
    }
  }

  // The resume command checks the rules again, so a refusal shows its message where a refused
  // start shows its own.
  protected async resume(sessionId: string): Promise<void> {
    this.startError.set(null);
    try {
      await this.tourBrowsing.resumeTour(sessionId);
      await this.router.navigate(['/exploration/tours', this.id(), 'run']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Could not resume the tour.'));
    }
  }

  // Opens the form empty for a new review, or filled with the existing one for an edit.
  protected openReviewForm(): void {
    const existing = this.review.hasValue() ? this.review.value() : null;
    this.reviewForm().reset(
      existing === null
        ? { ...EMPTY_REVIEW }
        : { rating: existing.rating, comment: existing.comment, imageUrls: [...existing.imageUrls] },
    );
    this.reviewError.set(null);
    this.imageError.set(null);
    this.uploadedUrl.set(null);
    this.reviewFormOpen.set(true);
  }

  protected cancelReviewForm(): void {
    this.reviewFormOpen.set(false);
  }

  // Images are added one at a time: each uploaded image joins the list in the form.
  protected async uploadImage(file: File): Promise<void> {
    this.imagePending.set(true);
    this.imageError.set(null);
    try {
      const uploaded = await this.images.upload(file);
      this.reviewForm.imageUrls().value.update((urls) => [...urls, uploaded.url]);
      this.uploadedUrl.set(uploaded.url);
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.imagePending.set(false);
    }
  }

  protected removeImage(index: number): void {
    const removed = this.reviewForm.imageUrls().value()[index];
    this.reviewForm.imageUrls().value.update((urls) => urls.filter((_, i) => i !== index));
    // The upload component would otherwise keep showing the image that was just removed.
    if (removed === this.uploadedUrl()) {
      this.uploadedUrl.set(null);
    }
  }

  // When the server refuses the review, its message stays under the form and the form stays
  // open and filled, so the buyer can read why and try again.
  protected async saveReview(event: Event): Promise<void> {
    event.preventDefault();
    const rating = this.reviewForm.rating().value();
    if (rating === null) {
      return;
    }
    const dto = {
      rating,
      comment: this.reviewForm.comment().value(),
      imageUrls: this.reviewForm.imageUrls().value(),
    };
    const hasReview = this.review.hasValue() && this.review.value() !== null;
    this.reviewSaving.set(true);
    this.reviewError.set(null);
    try {
      if (hasReview) {
        await this.tourBrowsing.editReview(this.id(), dto);
      } else {
        await this.tourBrowsing.writeReview(this.id(), dto);
      }
      this.reviewFormOpen.set(false);
      this.review.reload();
      // The saved review also changes the tour's rating and its place in the list of all reviews.
      this.reviewStatistics.reload();
      this.reviews.reload();
    } catch (failure) {
      this.reviewError.set(serverMessage(failure, 'Could not save the review.'));
    } finally {
      this.reviewSaving.set(false);
    }
  }

  protected backToFirstReviewPage(): void {
    this.reviewPage.set(1);
  }

  protected previousReviewPage(): void {
    this.reviewPage.update((page) => page - 1);
  }

  protected nextReviewPage(): void {
    this.reviewPage.update((page) => page + 1);
  }
}
