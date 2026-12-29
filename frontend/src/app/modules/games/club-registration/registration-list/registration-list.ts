import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { RegistrationSummaryDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-registration-list',
  styleUrl: './registration-list.scss',
  templateUrl: './registration-list.html',
})
export class RegistrationList {
  protected readonly auth = inject(Auth);
  protected readonly page = signal(1);

  protected readonly registrations = httpResource<PageResult<RegistrationSummaryDto>>(
    () => `/api/games/peak-conquest-registrations?page=${this.page()}&pageSize=${pageSize}`,
  );

  // The paging buttons stay on screen when loading fails, and value() throws in that state.
  protected readonly hasNextPage = computed(
    () =>
      this.registrations.hasValue() &&
      this.page() * pageSize < this.registrations.value().totalCount,
  );

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
