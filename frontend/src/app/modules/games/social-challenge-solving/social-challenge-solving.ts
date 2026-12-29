import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const CHALLENGES_URL = '/api/games/challenges';
const TRAITOR_GAMES_URL = '/api/games/traitor-games';

@Injectable({ providedIn: 'root' })
export class SocialChallengeSolving {
  private readonly http = inject(HttpClient);

  // No coordinates are sent: the server reads the saved position itself. Nothing comes back, so the page reloads its progress.
  async check(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${CHALLENGES_URL}/${id}/checks`, null));
  }

  // The Traitor offer is shown on the challenge page, so its commands live here. The server reads the position for the range rule.
  async acceptTraitorGame(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/accept`, null));
  }

  async declineTraitorGame(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/decline`, null));
  }

  // Starts the game or ends the offer when its time is up; otherwise the server changes nothing.
  async checkTraitorGame(gameId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${TRAITOR_GAMES_URL}/${gameId}/checks`, null));
  }
}
