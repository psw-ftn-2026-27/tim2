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

  // A point is named by the quiz of its task. No coordinates are sent: the server reads the saved positions itself.
  // Nothing comes back, so the page reloads the game and the points it can lock.
  async lockPoint(gameId: string, quizId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/points/${quizId}/locks`, null));
  }

  // Nothing comes back: the page moves to the challenge, which tells what became of the game.
  async leave(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/leave`, null));
  }

  // Starts or finishes the voting when it is time, and tells the server that the player is still here: without the
  // traitor's checks the server cancels the game.
  async checkVoting(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/voting-checks`, null));
  }
}
