import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { DiscountedTourDto } from '../../api/payment-api-types';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-sales',
  styleUrl: './sales.scss',
  templateUrl: './sales.html',
})
export class Sales {
  protected readonly auth = inject(Auth);

  // The server returns only the tours on discount today, sorted by the discount in the chosen
  // direction, one page at a time.
  protected readonly biggestFirst = signal(true);
  protected readonly page = signal(1);

  protected readonly tours = httpResource<PageResult<DiscountedTourDto>>(
    () =>
      `/api/payment/discounts/active?biggestFirst=${this.biggestFirst()}&page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.tours.value()?.totalCount ?? 0),
  );

  // A discount can expire while the explorer is on a later page, which then comes back empty;
  // the page offers the last one that still has tours.
  protected readonly pageIsGone = computed(
    () => this.page() > 1 && (this.tours.value()?.items.length ?? 0) === 0,
  );
  protected readonly lastPage = computed(() =>
    Math.max(1, Math.ceil((this.tours.value()?.totalCount ?? 0) / pageSize)),
  );

  protected toggleOrder(): void {
    this.biggestFirst.update((biggestFirst) => !biggestFirst);
    this.page.set(1);
  }

  protected goToLastPage(): void {
    this.page.set(this.lastPage());
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
