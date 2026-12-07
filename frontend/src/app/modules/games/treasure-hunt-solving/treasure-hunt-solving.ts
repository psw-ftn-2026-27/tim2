import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnswerQuizDto } from '../api/games-api-types';

const TREASURE_HUNTS_URL = '/api/games/treasure-hunts';

@Injectable({ providedIn: 'root' })
export class TreasureHuntSolving {
  private readonly http = inject(HttpClient);

  // No coordinates are sent: the server reads the saved position itself.
  async start(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/start`, null));
  }

  async answer(id: string, dto: AnswerQuizDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/answers`, dto));
  }

  async retryQuiz(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/quiz-retry`, null));
  }

  // No coordinates are sent: the server reads the saved position itself.
  async activateLocationChallenge(id: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/location-challenge-activation`, null),
    );
  }

  // No coordinates are sent: the server reads the saved position itself.
  // A check that finds no point also succeeds; the page learns what was found from the progress.
  async check(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/checks`, null));
  }

  async abandon(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TREASURE_HUNTS_URL}/${id}/abandon`, null));
  }
}
