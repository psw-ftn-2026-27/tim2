import { Component, computed, input, output } from '@angular/core';
import { TraitorPlayerDto, TraitorVotingDto } from '../../api/games-api-types';

// The voting phase. The page keeps the chosen player and sends the vote; this section only shows them and raises the clicks.
@Component({
  selector: 'app-traitor-voting',
  styleUrl: './traitor-voting.scss',
  templateUrl: './traitor-voting.html',
})
export class TraitorVoting {
  readonly voting = input.required<TraitorVotingDto>();
  // Everyone but the player. Those who left the game are listed too, but cannot be chosen.
  readonly players = input.required<TraitorPlayerDto[]>();
  readonly chosenPlayer = input<TraitorPlayerDto | null>(null);
  readonly busy = input(false);
  // The voting has ended while the page has no connection, so a vote can no longer be sent.
  readonly timeIsUp = input(false);
  readonly message = input<string | null>(null);

  readonly choosePlayer = output<TraitorPlayerDto>();
  readonly cancelChoice = output<void>();
  readonly confirmVote = output<TraitorPlayerDto>();

  // Empty until the player votes.
  protected readonly votedFor = computed(() =>
    this.players().find((player) => player.playerId === this.voting().votedForPlayerId),
  );

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
