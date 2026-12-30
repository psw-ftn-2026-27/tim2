import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { BudgetPlanDetailsDto, BudgetRecommendationsDto } from '../../api/payment-api-types';
import { Shopping } from '../../shopping/shopping';
import { BudgetChart } from '../budget-chart/budget-chart';

@Component({
  imports: [BudgetChart, LoginRequired, RouterLink],
  selector: 'app-budget-plan',
  styleUrl: './budget-plan.scss',
  templateUrl: './budget-plan.html',
})
export class BudgetPlan {
  protected readonly auth = inject(Auth);
  // Adding to the cart is Shopping's command: it also reloads the cart count in the header.
  private readonly shopping = inject(Shopping);

  readonly id = input.required<string>();

  protected readonly details = httpResource<BudgetPlanDetailsDto>(
    () => `/api/payment/budget-plans/${this.id()}`,
  );
  protected readonly recommendations = httpResource<BudgetRecommendationsDto>(
    () => `/api/payment/budget-plans/${this.id()}/recommendations`,
  );

  protected readonly pending = signal(false);
  protected readonly added = signal(false);
  protected readonly error = signal<string | null>(null);

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  protected async addToCart(tourId: string): Promise<void> {
    await this.addToursToCart([tourId]);
  }

  protected async addCombinationToCart(tourIds: string[]): Promise<void> {
    await this.addToursToCart(tourIds);
  }

  private async addToursToCart(tourIds: string[]): Promise<void> {
    this.pending.set(true);
    this.added.set(false);
    this.error.set(null);
    try {
      await this.shopping.addToursToCart({ tourIds });
      this.added.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not add the tours to the cart.'));
    } finally {
      // The tours now in the cart are no longer recommended.
      this.recommendations.reload();
      this.pending.set(false);
    }
  }

  protected tourIds(tours: { tourId: string }[]): string[] {
    return tours.map((tour) => tour.tourId);
  }
}
