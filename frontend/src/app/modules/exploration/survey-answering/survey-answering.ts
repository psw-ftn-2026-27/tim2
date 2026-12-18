import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SurveyAnswerDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/surveys';

@Injectable({ providedIn: 'root' })
export class SurveyAnswering {
  private readonly http = inject(HttpClient);

  async save(surveyId: string, dto: SurveyAnswerDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${surveyId}/answers/mine`, dto));
  }

  async delete(surveyId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${surveyId}/answers/mine`));
  }
}
