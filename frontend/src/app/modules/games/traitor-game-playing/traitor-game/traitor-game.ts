import { httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { Positions } from '../../../../shared/positions/positions';
import { serverMessage } from '../../../../shared/util/server-message';
import { TraitorGameDto, TraitorTaskQuestionDto } from '../../api/games-api-types';
import { TraitorGamePlaying } from '../traitor-game-playing';
import { TraitorTaskCard } from '../traitor-task-card/traitor-task-card';

@Component({
  imports: [LoginRequired, MapView, RouterLink, TraitorTaskCard],
  selector: 'app-traitor-game',
  styleUrl: './traitor-game.scss',
  templateUrl: './traitor-game.html',
})
export class TraitorGame {
  protected readonly auth = inject(Auth);
  private readonly playing = inject(TraitorGamePlaying);
  private readonly positions = inject(Positions);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<string>();

  // The server answers only with the asking player's role and tasks, and refuses a player who is not in the game.
  // It also works out from the saved position how far each task is, so the page reloads the game after saving it.
  protected readonly game = httpResource<TraitorGameDto>(() => `/api/games/traitor-games/${this.id()}`);

  // A task whose quiz no longer exists has no location, so it gets no pin.
  protected readonly taskPins = computed<MapLocation[]>(() => {
    const game = this.game.hasValue() ? this.game.value() : null;
    if (game === null) {
      return [];
    }
    const pins: MapLocation[] = [];
    game.tasks.forEach((task, index) => {
      if (task.location !== null) {
        const label = `${index + 1}`;
        pins.push({ latitude: task.location.latitude, longitude: task.location.longitude, name: `Task ${label}`, label });
      }
    });
    return pins;
  });

  protected readonly finishedTasks = computed(
    () => this.game.hasValue() && this.game.value().tasks.every((task) => task.isCorrect !== null),
  );

  protected readonly position = httpResource<UserPositionDto | null>(() => '/api/positions/mine');
  protected readonly youAreHere = computed<MapLocation | null>(() => {
    const position = this.position.hasValue() ? this.position.value() : null;
    return position === null ? null : { ...position, name: 'You are here' };
  });

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly failed = signal(false);

  // The server checks the range before it gives the question, so a task is opened by asking for its question.
  protected readonly openedQuizId = signal<string | null>(null);
  protected readonly question = httpResource<TraitorTaskQuestionDto>(() => {
    const quizId = this.openedQuizId();
    return quizId === null ? undefined : `/api/games/traitor-games/${this.id()}/tasks/${quizId}/question`;
  });
  // The opened question stays on screen after a reload, unless the task phase has ended.
  protected readonly shownQuestion = computed<TraitorTaskQuestionDto | null>(() => {
    const inTaskPhase = this.game.hasValue() && this.game.value().isInTaskPhase;
    return inTaskPhase && this.question.hasValue() ? this.question.value() : null;
  });

  protected readonly answering = signal(false);
  protected readonly answerError = signal<string | null>(null);
  // Set when the answer was stored, so a failed reload afterwards does not look like a failed answer.
  protected readonly answerSent = signal(false);

  constructor() {
    const timerId = setInterval(() => this.reloadIfTaskPhaseEnded(), 10_000);
    // Without this the timer keeps reloading the game after the player has left the page.
    this.destroyRef.onDestroy(() => clearInterval(timerId));
  }

  // The server decides whether the task phase lasts, and the page learns it only when the game loads. A player who
  // only waits would keep seeing the end time and the Open task buttons, so the game is reloaded once the end time
  // has passed. After that isInTaskPhase is false and the timer does nothing more.
  private reloadIfTaskPhaseEnded(): void {
    const game = this.game.hasValue() ? this.game.value() : null;
    if (game !== null && game.isInTaskPhase && new Date(game.tasksEndAt) <= new Date()) {
      this.game.reload();
    }
  }

  protected async save(location: MapLocation): Promise<void> {
    // One request at a time, so a click while saving is ignored.
    if (this.saving()) {
      return;
    }
    this.saving.set(true);
    this.saved.set(false);
    this.failed.set(false);
    try {
      await this.positions.save({ latitude: location.latitude, longitude: location.longitude });
      this.position.reload();
      this.game.reload();
      this.saved.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  // The game is reloaded on every click, so a task that cannot be opened because the task phase has ended also
  // shows that the phase has ended. The server's message about the failed opening stays, since it comes from the question.
  protected open(quizId: string): void {
    this.answerError.set(null);
    this.answerSent.set(false);
    this.game.reload();
    if (this.openedQuizId() === quizId) {
      this.question.reload();
    } else {
      this.openedQuizId.set(quizId);
    }
  }

  // The answer goes out at once. On success the card closes and the reloaded game shows whether it was correct;
  // on failure the question stays on screen with the server's message.
  protected async answer(quizId: string, optionIndex: number): Promise<void> {
    if (this.answering()) {
      return;
    }
    this.answering.set(true);
    this.answerError.set(null);
    try {
      await this.playing.answerTask(this.id(), quizId, { optionIndex });
      this.answerSent.set(true);
      this.openedQuizId.set(null);
    } catch (failure) {
      this.answerError.set(serverMessage(failure, 'Could not send the answer.'));
    } finally {
      this.game.reload();
      this.answering.set(false);
    }
  }

  protected questionFor(quizId: string): TraitorTaskQuestionDto | null {
    return this.openedQuizId() === quizId ? this.shownQuestion() : null;
  }

  protected messageFor(quizId: string): string | null {
    if (this.openedQuizId() !== quizId) {
      return null;
    }
    if (this.question.error()) {
      return serverMessage(this.question.error(), 'Could not open the task.');
    }
    return this.answerError();
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
