import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { TreasureHuntBadgeDto } from '../../api/games-api-types';

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-badge-list',
  styleUrl: './badge-list.scss',
  templateUrl: './badge-list.html',
})
export class BadgeList {
  protected readonly auth = inject(Auth);

  // The server sends the badges newest first, so the page keeps that order.
  protected readonly badges = httpResource<TreasureHuntBadgeDto[]>(
    () => '/api/games/treasure-hunt-badges',
  );

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }
}
