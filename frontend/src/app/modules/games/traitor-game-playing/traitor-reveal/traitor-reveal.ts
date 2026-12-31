import { Component, input } from '@angular/core';
import { TraitorPlayerDto, TraitorRevealDto, TraitorRevealedLockDto } from '../../api/games-api-types';

// How the game ended. The reveal gives the players only by ID, so their names come from the game.
@Component({
  selector: 'app-traitor-reveal',
  styleUrl: './traitor-reveal.scss',
  templateUrl: './traitor-reveal.html',
})
export class TraitorReveal {
  readonly reveal = input.required<TraitorRevealDto>();
  readonly players = input.required<TraitorPlayerDto[]>();

  protected nameOf(playerId: string): string {
    return this.players().find((player) => player.playerId === playerId)?.name ?? 'Unknown player';
  }

  // The players in range of a lock, with the traitor marked, so nobody has to look for their name above the table.
  protected namesOf(playerIds: string[]): string {
    const traitorId = this.reveal().traitorId;
    return playerIds
      .map((playerId) => (playerId === traitorId ? `${this.nameOf(playerId)} (traitor)` : this.nameOf(playerId)))
      .join(', ');
  }

  // The server records them with the first check after the start, so without a check in time there is no record.
  protected playersAtStart(lock: TraitorRevealedLockDto): string {
    if (lock.playersInRangeAtStartIds === null) {
      return 'Not recorded';
    }
    return this.namesOf(lock.playersInRangeAtStartIds) || 'Nobody';
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
