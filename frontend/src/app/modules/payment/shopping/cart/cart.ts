import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { CartDto, CartWithGiftCardDto, UsableGiftCardDto } from '../../api/payment-api-types';
import { Shopping } from '../shopping';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-cart',
  styleUrl: './cart.scss',
  templateUrl: './cart.html',
})
export class Cart {
  private readonly shopping = inject(Shopping);

  protected readonly cart = httpResource<CartDto>(() => '/api/payment/shopping/cart');
  protected readonly giftCards = httpResource<UsableGiftCardDto[]>(
    () => '/api/payment/shopping/gift-cards',
  );

  // An empty giftCardId means "No gift card".
  protected readonly form = form(signal({ giftCardId: '' }));

  // A gift card is offered only for a cart that costs something; an empty or free cart
  // is bought without one.
  protected readonly canUseGiftCard = computed(() => (this.cart.value()?.totalPrice ?? 0) > 0);
  private readonly chosenGiftCardId = computed(() =>
    this.canUseGiftCard() ? this.form.giftCardId().value() : '',
  );

  // Asks for the new price only while a gift card is chosen.
  protected readonly cartWithGiftCard = httpResource<CartWithGiftCardDto>(() => {
    const giftCardId = this.chosenGiftCardId();
    return giftCardId === '' ? undefined : `/api/payment/shopping/cart/gift-cards/${giftCardId}`;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly purchased = signal(false);
  protected readonly purchaseError = signal<string | null>(null);

  protected readonly isEmpty = computed(() => (this.cart.value()?.items.length ?? 0) === 0);

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  protected async removeFromCart(tourId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.shopping.removeFromCart(tourId);
      this.cart.reload();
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
    try {
      await this.shopping.purchase({ giftCardId: giftCardId === '' ? null : giftCardId });
      this.purchased.set(true);
      this.form().reset({ giftCardId: '' });
      this.cart.reload();
      this.giftCards.reload();
    } catch (failure) {
      this.purchaseError.set(serverMessage(failure, 'Could not complete the purchase.'));
    } finally {
      this.pending.set(false);
    }
  }
}
