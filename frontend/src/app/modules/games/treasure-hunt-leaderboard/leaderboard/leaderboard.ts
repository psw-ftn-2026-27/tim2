import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { TreasureHuntLeaderboardDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-leaderboard',
  styleUrl: './leaderboard.scss',
  templateUrl: './leaderboard.html',
})
export class Leaderboard {
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly page = signal(1);

  // The statistics come with every page of the table, so a page change reads them again too.
  protected readonly leaderboard = httpResource<TreasureHuntLeaderboardDto>(
    () =>
      `/api/games/treasure-hunts/${this.id()}/leaderboard?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () =>
      this.leaderboard.hasValue() &&
      this.page() * pageSize < this.leaderboard.value().entries.totalCount,
  );

  // Both roles open this page, so the back link leads to the treasure hunt page of the user's role.
  protected readonly backLink = computed(() =>
    this.auth.user()?.roles.includes('administrator')
      ? ['/games/treasure-hunts', this.id()]
      : ['/games/play/treasure-hunts', this.id()],
  );

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  // The server sends whole seconds; an empty value is shown as a dash.
  protected formatDuration(seconds: number | null): string {
    if (seconds === null) {
      return '—';
    }
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const rest = seconds % 60;
    return hours > 0 ? `${hours} h ${minutes} min ${rest} s` : `${minutes} min ${rest} s`;
  }
}
