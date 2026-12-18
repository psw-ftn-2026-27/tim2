import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const BASE_URL = '/api/payment/purchases/tours';

@Injectable({ providedIn: 'root' })
export class PurchaseViewing {
  private readonly http = inject(HttpClient);

  async refund(tourId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${tourId}/refund`, null));
  }
}
