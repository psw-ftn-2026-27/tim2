import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDetailsDto, ClubMemberDto } from '../../api/social-api-types';
import { ClubReading } from '../club-reading';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-club-detail',
  styleUrl: './club-detail.scss',
  templateUrl: './club-detail.html',
})
export class ClubDetail {
  private readonly clubReading = inject(ClubReading);
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly page = signal(1);

  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly members = httpResource<PageResult<ClubMemberDto>>(
    () => `/api/social/clubs/${this.id()}/members?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Only explorers can be members; an administrator just looks at the club.
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // The paging buttons are shown only when the members do not fit on one page.
  protected readonly hasMorePages = computed(
    () => (this.members.value()?.totalCount ?? 0) > pageSize,
  );

  protected readonly isFirstPage = computed(() => this.page() === 1);

  protected readonly isLastPage = computed(
    () => this.page() * pageSize >= (this.members.value()?.totalCount ?? 0),
  );

  protected async join(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubReading.join(this.id());
      this.club.reload();
      this.members.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not join the club.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async leave(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubReading.leave(this.id());
      // The page the user was on may no longer exist with one member less.
      this.page.set(1);
      this.club.reload();
      this.members.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not leave the club.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
