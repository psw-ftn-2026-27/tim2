import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreatePersonalGoalDto, UpdatePersonalGoalDto } from '../api/games-api-types';

const BASE_URL = '/api/games/personal-goals';

@Injectable({ providedIn: 'root' })
export class PersonalGoals {
  private readonly http = inject(HttpClient);

  async create(dto: CreatePersonalGoalDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdatePersonalGoalDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
