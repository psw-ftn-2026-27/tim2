import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreatePriceAlertDto, UpdatePriceAlertDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/price-alerts';

@Injectable({ providedIn: 'root' })
export class PriceAlertManagement {
  private readonly http = inject(HttpClient);

  async create(dto: CreatePriceAlertDto): Promise<string> {
    return await firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdatePriceAlertDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
