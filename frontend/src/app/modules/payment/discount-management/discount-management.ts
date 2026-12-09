import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateDiscountDto, UpdateDiscountDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/discounts';

@Injectable({ providedIn: 'root' })
export class DiscountManagement {
  private readonly http = inject(HttpClient);

  async create(dto: CreateDiscountDto): Promise<string> {
    return await firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdateDiscountDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  async endEarly(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/end`, null));
  }
}
