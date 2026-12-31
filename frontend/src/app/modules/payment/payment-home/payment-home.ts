import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../core/auth/auth';
import { LoginRequired } from '../../../core/auth/login-required/login-required';

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-payment-home',
  template: `
    <div class="stack">
      <h1>Payment</h1>
      @if (isAdministrator()) {
        <p><a routerLink="/payment/wallets">User wallets</a></p>
      }
      @if (isExplorer()) {
        <p><a routerLink="/payment/wallet">My wallet</a></p>
        <p><a routerLink="/payment/cart">My cart</a></p>
        <p><a routerLink="/payment/purchases">My purchases</a></p>
        <p><a routerLink="/payment/gift-cards">Gift cards</a></p>
        <p><a routerLink="/payment/coupons">Coupons</a></p>
        <p><a routerLink="/payment/discounts">Discounts</a></p>
        <p><a routerLink="/payment/sales">On sale</a></p>
        <p><a routerLink="/payment/price-alerts">Price alerts</a></p>
        <p><a routerLink="/payment/budget-plans">Budget plans</a></p>
        <p><a routerLink="/payment/sales-analytics">Earnings from my tours</a></p>
      }

      @if (!auth.isLoggedIn()) {
        <app-login-required />
      }
    </div>
  `,
})
export class PaymentHome {
  protected readonly auth = inject(Auth);

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );
}
