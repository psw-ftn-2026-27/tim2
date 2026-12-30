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

  protected namesOf(playerIds: string[]): string {
    return playerIds.map((playerId) => this.nameOf(playerId)).join(', ');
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
