import { Component, input } from '@angular/core';
import { TourReviewDto } from '../../api/exploration-api-types';

@Component({
  selector: 'app-my-review-card',
  styleUrl: './my-review-card.scss',
  templateUrl: './my-review-card.html',
})
export class MyReviewCard {
  readonly review = input.required<TourReviewDto>();

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }
}
