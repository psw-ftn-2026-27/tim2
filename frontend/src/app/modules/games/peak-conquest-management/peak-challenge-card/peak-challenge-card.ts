import { Component, input, output } from '@angular/core';
import { PeakChallengeDto } from '../../api/games-api-types';

// One challenge of a peak conquest. The page remembers which challenge is being removed, so
// two confirmations are never open at once.
@Component({
  selector: 'app-peak-challenge-card',
  styleUrl: './peak-challenge-card.scss',
  templateUrl: './peak-challenge-card.html',
})
export class PeakChallengeCard {
  readonly challenge = input.required<PeakChallengeDto>();
  readonly canChange = input(false);
  readonly isFirst = input(false);
  readonly isLast = input(false);
  readonly confirmingRemove = input(false);
  readonly busy = input(false);

  readonly moveUp = output<void>();
  readonly moveDown = output<void>();
  readonly edit = output<void>();
  readonly askToRemove = output<void>();
  readonly confirmRemove = output<void>();
  readonly cancelRemove = output<void>();
}
