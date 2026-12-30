import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { TourSessionStatisticsDto, TourSessionSummaryDto } from '../../api/exploration-api-types';
import { formatDuration } from '../../tour-statistics/key-point-statistics-details/key-point-statistics-details';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { SessionStatistics } from '../session-statistics/session-statistics';

const pageSize = 10;

export function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('en-GB');
}

@Component({
  imports: [LoginRequired, RouterLink, SessionStatistics],
  selector: 'app-my-sessions',
  styleUrl: './my-sessions.scss',
  templateUrl: './my-sessions.html',
})
export class MySessions {
  protected readonly auth = inject(Auth);

  protected readonly page = signal(1);

  // The server returns the sessions of the tourist newest first, one page at a time.
  protected readonly sessions = httpResource<PageResult<TourSessionSummaryDto>>(() => {
    const params = new URLSearchParams();
    params.append('page', String(this.page()));
    params.append('pageSize', String(pageSize));
    return `/api/exploration/tour-sessions/mine?${params.toString()}`;
  });

  // The statistics cover all sessions and read no page, so changing the page does not reload them.
  protected readonly statistics = httpResource<TourSessionStatisticsDto>(
    () => '/api/exploration/tour-sessions/mine/statistics',
  );

  protected readonly isFirstPage = computed(() => this.page() === 1);

  protected readonly isLastPage = computed(
    () => this.page() * pageSize >= (this.sessions.value()?.totalCount ?? 0),
  );

  protected readonly formatDuration = formatDuration;
  protected readonly formatDate = formatDate;

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
