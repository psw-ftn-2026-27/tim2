import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BudgetRecommendationsDto } from '../../api/payment-api-types';

// The bar of recommended tours and the combination of them that fits together. The page adds the
// tours it raises to the cart.
@Component({
  imports: [RouterLink],
  selector: 'app-budget-recommendations',
  styleUrl: './budget-recommendations.scss',
  templateUrl: './budget-recommendations.html',
})
export class BudgetRecommendations {
  readonly recommendations = input.required<BudgetRecommendationsDto>();
  readonly remaining = input.required<number>();
  readonly pending = input.required<boolean>();
  readonly addToCart = output<string[]>();

  protected tourIds(tours: { tourId: string }[]): string[] {
    return tours.map((tour) => tour.tourId);
  }
}
