import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { LocationSearchRecordDto, TourReviewDataDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-location-searches';
const TOURS_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourBrowsing {
  private readonly http = inject(HttpClient);

  async saveLocationSearch(dto: LocationSearchRecordDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async startTour(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TOURS_URL}/${id}/start`, {}));
  }

  // The id is the id of the abandoned session, not of the tour.
  async resumeTour(sessionId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TOURS_URL}/sessions/${sessionId}/resume`, {}));
  }

  async writeReview(tourId: string, dto: TourReviewDataDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TOURS_URL}/${tourId}/reviews`, dto));
  }

  async editReview(tourId: string, dto: TourReviewDataDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${TOURS_URL}/${tourId}/reviews/mine`, dto));
  }
}
