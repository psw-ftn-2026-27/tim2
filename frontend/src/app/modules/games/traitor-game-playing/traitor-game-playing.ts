import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnswerTraitorTaskDto, CastTraitorVoteDto } from '../api/games-api-types';

const TRAITOR_GAMES_URL = '/api/games/traitor-games';

@Injectable({ providedIn: 'root' })
export class TraitorGamePlaying {
  private readonly http = inject(HttpClient);

  // No coordinates are sent: the server reads the saved position itself. Nothing comes back, so the page reloads the
  // game to show whether the answer was correct.
  async answerTask(gameId: string, quizId: string, dto: AnswerTraitorTaskDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/tasks/${quizId}/answers`, dto));
  }

  async castVote(gameId: string, dto: CastTraitorVoteDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/votes`, dto));
  }

  // Starts or finishes the voting when it is time; otherwise the server changes nothing.
  async checkVoting(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/voting-checks`, null));
  }
}
