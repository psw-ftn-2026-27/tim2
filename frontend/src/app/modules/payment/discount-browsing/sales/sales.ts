import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { DiscountedTourDto } from '../../api/payment-api-types';

const pageSize = 20;

@Component({
  imports: [RouterLink],
  selector: 'app-sales',
  styleUrl: './sales.scss',
  templateUrl: './sales.html',
})
export class Sales {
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

  protected toggleOrder(): void {
    this.biggestFirst.update((biggestFirst) => !biggestFirst);
    this.page.set(1);
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
