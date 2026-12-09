import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { XpGainDto, XpHistoryDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-xp-history-list',
  styleUrl: './xp-history-list.scss',
  templateUrl: './xp-history-list.html',
})
export class XpHistoryList {
  protected readonly auth = inject(Auth);
  protected readonly page = signal(1);

  protected readonly history = httpResource<XpHistoryDto>(
    () => `/api/games/xp-history?page=${this.page()}&pageSize=${pageSize}`,
  );

  // The paging buttons stay on screen when loading fails, and value() throws in that state.
  protected readonly hasNextPage = computed(
    () => this.history.hasValue() && this.page() * pageSize < this.history.value().gains.totalCount,
  );

  // The server sends no name when the challenge the XP came from has been deleted.
  protected challengeName(gain: XpGainDto): string {
    if (gain.challengeName !== null) {
      return gain.challengeName;
    }
    switch (gain.source) {
      case 'Quiz':
        return 'Deleted quiz';
      case 'LocationChallenge':
        return 'Deleted location challenge';
      case 'SocialChallenge':
        return 'Deleted social challenge';
      case 'TreasureHunt':
        return 'Deleted treasure hunt';
    }
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
