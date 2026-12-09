import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PublishedSurveyDto } from '../../api/exploration-api-types';
import { SurveyAnswering } from '../survey-answering';

const pageSize = 10;

@Component({
  imports: [RouterLink],
  selector: 'app-published-surveys',
  styleUrl: './published-surveys.scss',
  templateUrl: './published-surveys.html',
})
export class PublishedSurveys {
  private readonly surveyAnswering = inject(SurveyAnswering);

  protected readonly page = signal(1);

  protected readonly surveys = httpResource<PageResult<PublishedSurveyDto>>(
    () => `/api/exploration/surveys/published?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly isFirstPage = computed(() => this.page() === 1);

  protected readonly isLastPage = computed(
    () => this.page() * pageSize >= (this.surveys.value()?.totalCount ?? 0),
  );

  protected async delete(surveyId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyAnswering.delete(surveyId);
      this.surveys.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete your answer.'));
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
