import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { PublishedPeakConquestSummaryDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-published-peak-conquest-list',
  styleUrl: './published-peak-conquest-list.scss',
  templateUrl: './published-peak-conquest-list.html',
})
export class PublishedPeakConquestList {
  protected readonly auth = inject(Auth);
  protected readonly page = signal(1);

  protected readonly conquests = httpResource<PageResult<PublishedPeakConquestSummaryDto>>(
    () => `/api/games/published-peak-conquests?page=${this.page()}&pageSize=${pageSize}`,
  );

  // The paging buttons stay on screen when loading fails, and value() throws in that state.
  protected readonly hasNextPage = computed(
    () => this.conquests.hasValue() && this.page() * pageSize < this.conquests.value().totalCount,
  );

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
