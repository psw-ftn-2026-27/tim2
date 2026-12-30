import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PreferredRegionDataDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/preferred-regions';

@Injectable({ providedIn: 'root' })
export class PreferredRegionManagement {
  private readonly http = inject(HttpClient);

  async add(dto: PreferredRegionDataDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async change(id: string, dto: PreferredRegionDataDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
