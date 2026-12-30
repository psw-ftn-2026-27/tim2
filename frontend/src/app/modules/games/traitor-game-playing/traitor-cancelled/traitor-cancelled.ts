import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TraitorGameDto } from '../../api/games-api-types';

// Shown instead of the tasks or the voting to every player of a cancelled game, the traitor too.
@Component({
  imports: [RouterLink],
  selector: 'app-traitor-cancelled',
  styleUrl: './traitor-cancelled.scss',
  templateUrl: './traitor-cancelled.html',
})
export class TraitorCancelled {
  readonly game = input.required<TraitorGameDto>();
}
