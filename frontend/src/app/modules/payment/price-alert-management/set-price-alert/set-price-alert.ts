import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourOfferDto } from '../../api/payment-api-types';
import { PriceAlertManagement } from '../price-alert-management';

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-set-price-alert',
  styleUrl: './set-price-alert.scss',
  templateUrl: './set-price-alert.html',
})
export class SetPriceAlert {
  protected readonly auth = inject(Auth);
  private readonly priceAlertManagement = inject(PriceAlertManagement);
  private readonly router = inject(Router);

  readonly tourId = input.required<string>();

  protected readonly offer = httpResource<TourOfferDto>(
    () => `/api/payment/shopping/tours/${this.tourId()}`,
  );
  // What the tour costs today, after a discount that applies.
  protected readonly currentPrice = computed(() => {
    const offer = this.offer.hasValue() ? this.offer.value() : null;
    return offer === null ? 0 : (offer.discountedPrice ?? offer.price);
  });

  // The same rules the server enforces, so the user sees them before pressing Save.
  protected readonly form = form(signal({ targetPrice: 1 }), (path) => {
    required(path.targetPrice, { message: 'A price is required.' });
    min(path.targetPrice, 1, { message: 'The price must be at least 1 EC.' });
    validate(path.targetPrice, ({ value }) =>
      value() < this.currentPrice()
        ? undefined
        : { kind: 'notBelowCurrent', message: 'The price must be below the current price.' },
    );
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.priceAlertManagement.create({
        productId: this.tourId(),
        targetPrice: this.form.targetPrice().value(),
      });
      await this.router.navigate(['/payment/price-alerts']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not set the price alert.'));
    } finally {
      this.pending.set(false);
    }
  }
}
