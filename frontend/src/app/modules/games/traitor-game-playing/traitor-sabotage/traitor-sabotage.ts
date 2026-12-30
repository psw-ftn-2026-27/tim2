import { Component, input, output } from '@angular/core';
import { TraitorLockOptionsDto, TraitorLockPointDto } from '../../api/games-api-types';

// What only the traitor sees in the task phase: the locks left and every point of the game, without whose task it is.
// The page keeps the chosen point and sends the lock; this section only shows them and raises the clicks.
@Component({
  selector: 'app-traitor-sabotage',
  styleUrl: './traitor-sabotage.scss',
  templateUrl: './traitor-sabotage.html',
})
export class TraitorSabotage {
  // Empty while the points are loading or could not be loaded.
  readonly options = input<TraitorLockOptionsDto | null>(null);
  readonly loadFailed = input(false);
  readonly chosenPoint = input<TraitorLockPointDto | null>(null);
  readonly busy = input(false);
  readonly message = input<string | null>(null);

  readonly choosePoint = output<TraitorLockPointDto>();
  readonly cancelChoice = output<void>();
  readonly confirmLock = output<TraitorLockPointDto>();

  // The reasons only help the traitor; the server checks the same rules and its answer counts.
  protected canLock(point: TraitorLockPointDto): boolean {
    return point.refusalReason === null && point.metersToRange === 0;
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
