import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TourSessionSummaryDto } from '../../api/exploration-api-types';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

// The duration in whole minutes, with hours once it reaches an hour. The details page uses it too.
export function formatDuration(seconds: number): string {
  const totalMinutes = Math.round(seconds / 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  return hours > 0 ? `${hours} h ${minutes} min` : `${minutes} min`;
}

export function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('en-GB');
}

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-my-sessions',
  styleUrl: './my-sessions.scss',
  templateUrl: './my-sessions.html',
})
export class MySessions {
  protected readonly auth = inject(Auth);

  // The server returns every session of the tourist, newest first, without paging.
  protected readonly sessions = httpResource<TourSessionSummaryDto[]>(
    () => '/api/exploration/tour-sessions/mine',
  );

  protected readonly formatDuration = formatDuration;
  protected readonly formatDate = formatDate;
}
