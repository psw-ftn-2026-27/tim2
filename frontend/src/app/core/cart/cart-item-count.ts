import { httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Auth } from '../auth/auth';

// Payment's agreed address for the header, read with this type of its own, like core/home does
// with Exploration's featured tours.
export interface CartItemCountDto {
  count: number;
}

// The header shows this count on every page, so the read lives here instead of in a page.
// Payment's Shopping service calls reload() after each cart command, so the count changes at once.
@Injectable({ providedIn: 'root' })
export class CartItemCount {
  private readonly auth = inject(Auth);

  // Only explorers have a cart. Reading the user makes the count load again on every login and
  // stop on logout.
  readonly count = httpResource<CartItemCountDto>(() =>
    this.auth.user()?.roles.includes('explorer') ? '/api/payment/shopping/cart/count' : undefined,
  );

  reload(): void {
    this.count.reload();
  }
}
