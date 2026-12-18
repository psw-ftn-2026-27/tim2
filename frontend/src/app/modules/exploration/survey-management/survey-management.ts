import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateSurveyDto, SurveyDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/surveys';

@Injectable({ providedIn: 'root' })
export class SurveyManagement {
  private readonly http = inject(HttpClient);

  async create(dto: CreateSurveyDto): Promise<SurveyDto> {
    return firstValueFrom(this.http.post<SurveyDto>(BASE_URL, dto));
  }

  async publish(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, {}));
  }

  async close(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/close`, {}));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
