import { Component, computed, input, output } from '@angular/core';
import { TraitorTaskDto, TraitorTaskQuestionDto } from '../../api/games-api-types';

// One task of the player. The page decides everything and passes it in; the card only shows it and raises the clicks.
@Component({
  selector: 'app-traitor-task-card',
  styleUrl: './traitor-task-card.scss',
  templateUrl: './traitor-task-card.html',
})
export class TraitorTaskCard {
  readonly task = input.required<TraitorTaskDto>();
  readonly number = input.required<number>();
  readonly isInTaskPhase = input.required<boolean>();
  readonly question = input<TraitorTaskQuestionDto | null>(null);
  readonly busy = input(false);
  readonly message = input<string | null>(null);
  // The end of the lock that lasts on the task's point now, or empty without one. Then nobody can open the task.
  readonly lockedUntil = input<string | null>(null);

  readonly open = output<void>();
  readonly answer = output<number>();

  // A task whose quiz no longer exists, an answered task and a task after the task phase cannot be opened.
  protected readonly canBeSolved = computed(
    () => this.isInTaskPhase() && this.task().isCorrect === null && this.task().location !== null,
  );

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
