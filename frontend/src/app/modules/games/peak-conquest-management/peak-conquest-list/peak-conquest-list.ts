import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { PeakConquestSummaryDto } from '../../api/games-api-types';

const pageSize = 20;

@Component({
  imports: [RouterLink],
  selector: 'app-peak-conquest-list',
  styleUrl: './peak-conquest-list.scss',
  templateUrl: './peak-conquest-list.html',
})
export class PeakConquestList {
  protected readonly page = signal(1);

  protected readonly conquests = httpResource<PageResult<PeakConquestSummaryDto>>(
    () => `/api/games/peak-conquests?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () =>
      this.conquests.hasValue() && this.page() * pageSize < this.conquests.value().totalCount,
  );

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
