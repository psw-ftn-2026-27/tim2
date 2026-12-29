import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const TOURS_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourSessionHistory {
  private readonly http = inject(HttpClient);

  // The id is the id of the abandoned session, not of the tour.
  async resume(sessionId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TOURS_URL}/sessions/${sessionId}/resume`, {}));
  }
}
