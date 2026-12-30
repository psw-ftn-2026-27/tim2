import { Component, input } from '@angular/core';
import { TraitorStartedLockDto } from '../../api/games-api-types';

// The locks that have started, the same for every player, the traitor too; never who locked the point. In the task
// phase each lock shows whether it still lasts; in the voting it stays as a reminder, without its state.
@Component({
  selector: 'app-traitor-locked-points',
  styleUrl: './traitor-locked-points.scss',
  templateUrl: './traitor-locked-points.html',
})
export class TraitorLockedPoints {
  readonly locks = input.required<TraitorStartedLockDto[]>();
  readonly showState = input.required<boolean>();

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
