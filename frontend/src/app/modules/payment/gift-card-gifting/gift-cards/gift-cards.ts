import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { GiftCardOverviewDto, WalletBalanceDto } from '../../api/payment-api-types';
import { GiftCardList } from '../gift-card-list/gift-card-list';

@Component({
  imports: [GiftCardList, LoginRequired, RouterLink],
  selector: 'app-gift-cards',
  styleUrl: './gift-cards.scss',
  templateUrl: './gift-cards.html',
})
export class GiftCards {
  protected readonly auth = inject(Auth);

  protected readonly balance = httpResource<WalletBalanceDto>(() => '/api/payment/wallet/balance');

  protected readonly overview = httpResource<GiftCardOverviewDto>(() => '/api/payment/gift-cards');
}
