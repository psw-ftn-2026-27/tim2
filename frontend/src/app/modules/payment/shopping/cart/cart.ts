import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  BudgetPlanDto,
  CartDto,
  CartWithCouponDto,
  CartWithGiftCardDto,
  UsableGiftCardDto,
} from '../../api/payment-api-types';
import { Shopping } from '../shopping';

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-cart',
  styleUrl: './cart.scss',
  templateUrl: './cart.html',
})
export class Cart {
  protected readonly auth = inject(Auth);
  private readonly shopping = inject(Shopping);

  protected readonly cart = httpResource<CartDto>(() => '/api/payment/shopping/cart');
  protected readonly giftCards = httpResource<UsableGiftCardDto[]>(
    () => '/api/payment/shopping/gift-cards',
  );

  // An empty giftCardId means "No gift card".
  protected readonly form = form(signal({ couponCode: '', giftCardId: '' }));

  // The code the customer last applied with "Apply coupon"; empty means no coupon.
  // Typing in the field changes nothing until the button is clicked again.
  private readonly appliedCouponCode = signal('');
  protected readonly hasAppliedCoupon = computed(() => this.appliedCouponCode() !== '');
  // A code typed but not applied, still being checked, or turned away by the server would be
  // left out of the purchase, so Buy waits until the coupon is accepted or the field is cleared.
  // A reload of the same code keeps the accepted discount, so it does not lock Buy.
  protected readonly hasUnappliedCouponCode = computed(() => {
    const typedCode = this.form.couponCode().value().trim();
    return (
      typedCode !== '' &&
      (typedCode !== this.appliedCouponCode() || !this.cartWithCoupon.hasValue())
    );
  });
  // The hint under the field is only for a code that was typed but not applied yet.
  protected readonly isCouponCodeNotApplied = computed(() => {
    const typedCode = this.form.couponCode().value().trim();
    return typedCode !== '' && typedCode !== this.appliedCouponCode();
  });

  // Asks for the discount only while a code is applied.
  protected readonly cartWithCoupon = httpResource<CartWithCouponDto>(() => {
    const couponCode = this.appliedCouponCode();
    return couponCode === ''
      ? undefined
      : `/api/payment/shopping/cart/coupons/${encodeURIComponent(couponCode)}`;
  });
  protected readonly couponError = computed(() =>
    this.cartWithCoupon.error()
      ? serverMessage(this.cartWithCoupon.error(), 'Could not apply the coupon.')
      : null,
  );

  // Only a coupon the server accepted lowers the price for the gift card and the purchase.
  private readonly validCouponCode = computed(() =>
    this.cartWithCoupon.hasValue() ? this.appliedCouponCode() : '',
  );

  // A gift card is offered only for a cart that costs something; an empty or free cart
  // is bought without one.
  protected readonly canUseGiftCard = computed(() => (this.cart.value()?.totalPrice ?? 0) > 0);
  private readonly chosenGiftCardId = computed(() =>
    this.canUseGiftCard() ? this.form.giftCardId().value() : '',
  );

  // Asks for the new price only while a gift card is chosen. With a valid coupon the
  // gift card discounts the total already lowered by the coupon.
  protected readonly cartWithGiftCard = httpResource<CartWithGiftCardDto>(() => {
    const giftCardId = this.chosenGiftCardId();
    if (giftCardId === '') {
      return undefined;
    }
    const url = `/api/payment/shopping/cart/gift-cards/${giftCardId}`;
    const couponCode = this.validCouponCode();
    return couponCode === '' ? url : `${url}?couponCode=${encodeURIComponent(couponCode)}`;
  });

  // What the purchase would add to a budget plan: the total after a valid coupon, the part a gift
  // card pays included, the same price the plan counts once the tours are bought.
  private readonly budgetedTotal = computed(() =>
    this.cartWithCoupon.hasValue() && this.validCouponCode() !== ''
      ? this.cartWithCoupon.value().newTotalPrice
      : (this.cart.value()?.totalPrice ?? 0),
  );
  // The plans this purchase would take over their budget; only a warning, Buy stays enabled.
  protected readonly exceededPlans = httpResource<BudgetPlanDto[]>(() =>
    this.isEmpty() ? undefined : `/api/payment/budget-plans/exceeded?amount=${this.budgetedTotal()}`,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly purchased = signal(false);
  protected readonly purchaseError = signal<string | null>(null);

  protected readonly isEmpty = computed(() => (this.cart.value()?.items.length ?? 0) === 0);

  protected applyCoupon(): void {
    const couponCode = this.form.couponCode().value().trim();
    if (couponCode === this.appliedCouponCode()) {
      this.cartWithCoupon.reload();
    } else {
      this.appliedCouponCode.set(couponCode);
    }
  }

  // Forgets the applied coupon, so the page stops showing its discount and Buy sends no code.
  protected removeCoupon(): void {
    this.appliedCouponCode.set('');
    this.form.couponCode().value.set('');
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  protected async removeFromCart(tourId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.shopping.removeFromCart(tourId);
      this.cart.reload();
      this.cartWithCoupon.reload();
      this.cartWithGiftCard.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not remove the tour from the cart.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async purchase(): Promise<void> {
    this.pending.set(true);
    this.purchased.set(false);
    this.purchaseError.set(null);
    const giftCardId = this.chosenGiftCardId();
    const couponCode = this.validCouponCode();
    try {
      await this.shopping.purchase({
        giftCardId: giftCardId === '' ? null : giftCardId,
        couponCode: couponCode === '' ? null : couponCode,
      });
      this.purchased.set(true);
      this.form().reset({ couponCode: '', giftCardId: '' });
      this.appliedCouponCode.set('');
      this.cart.reload();
      this.giftCards.reload();
    } catch (failure) {
      this.purchaseError.set(serverMessage(failure, 'Could not complete the purchase.'));
    } finally {
      this.pending.set(false);
    }
  }
}
