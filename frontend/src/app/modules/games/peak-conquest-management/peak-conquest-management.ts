import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreatePeakConquestDto,
  PeakChallengeContentDto,
  PublishPeakConquestDto,
  UpdatePeakConquestDto,
} from '../api/games-api-types';

const BASE_URL = '/api/games/peak-conquests';

@Injectable({ providedIn: 'root' })
export class PeakConquestManagement {
  private readonly http = inject(HttpClient);

  async create(dto: CreatePeakConquestDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async update(id: string, dto: UpdatePeakConquestDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  async publish(id: string, dto: PublishPeakConquestDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, dto));
  }

  async retire(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/retire`, null));
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/archive`, null));
  }

  async addChallenge(id: string, dto: PeakChallengeContentDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/challenges`, dto));
  }

  async updateChallenge(
    id: string,
    challengeId: string,
    dto: PeakChallengeContentDto,
  ): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}/challenges/${challengeId}`, dto));
  }

  async moveChallengeUp(id: string, challengeId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${id}/challenges/${challengeId}/move-up`, null),
    );
  }

  async moveChallengeDown(id: string, challengeId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${id}/challenges/${challengeId}/move-down`, null),
    );
  }

  async removeChallenge(id: string, challengeId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}/challenges/${challengeId}`));
  }
}
