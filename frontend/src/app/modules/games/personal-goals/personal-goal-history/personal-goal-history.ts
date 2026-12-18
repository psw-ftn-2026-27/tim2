import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { GoalType, PersonalGoalHistoryDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-personal-goal-history',
  styleUrl: './personal-goal-history.scss',
  templateUrl: './personal-goal-history.html',
})
export class PersonalGoalHistory {
  protected readonly auth = inject(Auth);
  protected readonly page = signal(1);

  protected readonly history = httpResource<PersonalGoalHistoryDto>(
    () => `/api/games/personal-goals/history?page=${this.page()}&pageSize=${pageSize}`,
  );

  // The paging buttons stay on screen when loading fails, and value() throws in that state.
  protected readonly hasNextPage = computed(
    () => this.history.hasValue() && this.page() * pageSize < this.history.value().goals.totalCount,
  );

  // A player with no ended goals sees only a message, without statistics, list or paging.
  protected readonly hasNoEndedGoals = computed(
    () => this.history.hasValue() && this.history.value().goals.totalCount === 0,
  );

  protected goalTypeLabel(type: GoalType): string {
    switch (type) {
      case 'CollectXp':
        return 'Collect XP';
      case 'SolveQuizzes':
        return 'Solve quizzes';
      case 'SolveLocationChallenges':
        return 'Solve location challenges';
      case 'SolveSocialChallenges':
        return 'Solve social challenges';
      case 'CompleteTreasureHunts':
        return 'Complete treasure hunts';
    }
  }

  // The server sends a fraction from 0 to 1, or null when the type has no ended goals.
  protected formatRate(rate: number | null): string {
    return rate === null ? '-' : `${Math.round(rate * 100)} %`;
  }

  // The server sends a TimeSpan as text, such as "2.05:30:00.5" (2 days, 5 h 30 min) or
  // "05:30:00" when it is shorter than a day, or null when the type has no completed goals.
  protected formatDuration(duration: string | null): string {
    if (duration === null) {
      return '-';
    }
    const match = /^(?:(\d+)\.)?(\d+):(\d+)/.exec(duration);
    if (match === null) {
      return duration;
    }
    const days = Number(match[1] ?? 0);
    const hours = Number(match[2]);
    const minutes = Number(match[3]);
    if (days > 0) {
      return `${days} d ${hours} h`;
    }
    if (hours === 0 && minutes === 0) {
      return 'Less than a minute';
    }
    return `${hours} h ${minutes} min`;
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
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
