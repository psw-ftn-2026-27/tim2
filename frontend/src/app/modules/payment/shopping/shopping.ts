import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CartItemCount } from '../../../core/cart/cart-item-count';
import { AddToursToCartDto, PurchaseCartDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/shopping/cart/items';
const PURCHASE_URL = '/api/payment/shopping/cart/purchase';

@Injectable({ providedIn: 'root' })
export class Shopping {
  private readonly http = inject(HttpClient);
  // The cart count in the header; every command that changes the cart reloads it.
  private readonly cartItemCount = inject(CartItemCount);

  async addToCart(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${tourId}`, null));
    this.cartItemCount.reload();
  }

  // Adds several tours at once, all or none; the budget plan page uses it for its combination.
  async addToursToCart(dto: AddToursToCartDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
    this.cartItemCount.reload();
  }

  async removeFromCart(tourId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${tourId}`));
    this.cartItemCount.reload();
  }

  async purchase(dto: PurchaseCartDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(PURCHASE_URL, dto));
    this.cartItemCount.reload();
  }
}
