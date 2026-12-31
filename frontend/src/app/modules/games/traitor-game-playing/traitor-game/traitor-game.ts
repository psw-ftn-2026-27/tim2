import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { Positions } from '../../../../shared/positions/positions';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  QuizLocationDto,
  TraitorGameDto,
  TraitorLockOptionsDto,
  TraitorLockPointDto,
  TraitorPlayerDto,
  TraitorRevealDto,
  TraitorTaskQuestionDto,
} from '../../api/games-api-types';
import { TraitorCancelled } from '../traitor-cancelled/traitor-cancelled';
import { TraitorGamePlaying } from '../traitor-game-playing';
import { TraitorLeaving } from '../traitor-leaving/traitor-leaving';
import { TraitorLockedPoints } from '../traitor-locked-points/traitor-locked-points';
import { TraitorReveal } from '../traitor-reveal/traitor-reveal';
import { TraitorSabotage } from '../traitor-sabotage/traitor-sabotage';
import { TraitorTaskCard } from '../traitor-task-card/traitor-task-card';
import { TraitorVoting } from '../traitor-voting/traitor-voting';

// The request did not reach the server (status 0) or the server itself failed, so trying again later may help.
function isConnectionFailure(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && (failure.status === 0 || failure.status >= 500);
}

// Another player changed the game at the same moment, so the server stored nothing from this request.
function isConflict(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && failure.status === 409;
}

@Component({
  imports: [
    LoginRequired,
    MapView,
    RouterLink,
    TraitorCancelled,
    TraitorLeaving,
    TraitorLockedPoints,
    TraitorReveal,
    TraitorSabotage,
    TraitorTaskCard,
    TraitorVoting,
  ],
  selector: 'app-traitor-game',
  styleUrl: './traitor-game.scss',
  templateUrl: './traitor-game.html',
})
export class TraitorGame {
  protected readonly auth = inject(Auth);
  private readonly playing = inject(TraitorGamePlaying);
  private readonly positions = inject(Positions);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<string>();

  // The server answers only with the asking player's role and tasks, and refuses a player who is not in the game.
  // It also works out from the saved position how far each task is, so the page reloads the game after saving it.
  protected readonly game = httpResource<TraitorGameDto>(() => `/api/games/traitor-games/${this.id()}`);

  // The tasks or the voting last and the player is still in the game.
  private readonly active = computed(() => {
    const game = this.game.hasValue() ? this.game.value() : null;
    return game !== null && !game.hasLeft && (game.status === 'InProgress' || game.status === 'Voting');
  });

  // The server refuses the points to lock to anyone but the traitor and outside the task phase, so only then do they
  // have an address. A boolean, so a reloaded game does not ask for them again by itself; the page reloads them.
  private readonly canSabotage = computed(
    () => this.game.hasValue() && this.game.value().isTraitor === true && this.game.value().isInTaskPhase,
  );
  protected readonly lockOptions = httpResource<TraitorLockOptionsDto>(() =>
    this.canSabotage() ? `/api/games/traitor-games/${this.id()}/lock-options` : undefined,
  );

  // The game is reloaded every 10 s, and the map fits its view again whenever it gets new pins. The pins are kept
  // as text, so while they stay the same they are not made again and the player's zoom stays.
  private readonly pinsText = computed(() => JSON.stringify(this.makePins()));
  protected readonly taskPins = computed<MapLocation[]>(() => JSON.parse(this.pinsText()));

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
  // Set when the server accepted the answer, so a failed reload afterwards does not look like a failed answer.
  protected readonly answerSent = signal(false);

  protected readonly otherPlayers = computed<TraitorPlayerDto[]>(() => {
    const players = this.game.hasValue() ? this.game.value().players : [];
    return players.filter((player) => player.playerId !== this.auth.user()?.id);
  });

  // Kept apart from the points, so a check that reloads them leaves an open confirmation as it is.
  protected readonly chosenPoint = signal<TraitorLockPointDto | null>(null);
  protected readonly locking = signal(false);
  protected readonly lockError = signal<string | null>(null);

  // Kept apart from the game, so a check that reloads the game leaves an open confirmation as it is.
  protected readonly chosenPlayer = signal<TraitorPlayerDto | null>(null);
  // Stays true after a stored vote, which is final, so Confirm is not enabled again before the reloaded game shows it.
  protected readonly castingVote = signal(false);
  protected readonly voteError = signal<string | null>(null);

  // The same for every role, so the button does not tell who the traitor is.
  protected readonly canLeave = computed(
    () => this.active() && this.game.hasValue() && !this.game.value().voting?.votedForPlayerId,
  );
  protected readonly confirmingLeave = signal(false);
  // Stays true after a successful leaving, until the challenge page opens.
  protected readonly leaving = signal(false);
  protected readonly leaveError = signal<string | null>(null);

  // The server refuses the reveal before the voting ends and to a player who left, so then it has no address.
  private readonly finished = computed(
    () => this.game.hasValue() && this.game.value().status === 'Finished' && !this.game.value().hasLeft,
  );
  protected readonly reveal = httpResource<TraitorRevealDto>(() =>
    this.finished() ? `/api/games/traitor-games/${this.id()}/reveal` : undefined,
  );

  protected readonly checking = signal(false);
  protected readonly checkError = signal<string | null>(null);
  // Once the game is over no check is sent to clear the message, so it is not shown any more.
  protected readonly shownCheckError = computed(() => (this.active() ? this.checkError() : null));

  // The game does not exist or the player may not see it, so trying again does not help.
  protected readonly unavailable = computed(() => {
    const error = this.game.error();
    return error instanceof HttpErrorResponse && (error.status === 403 || error.status === 404);
  });
  // While the connection is lost the game is not reloaded, because a failed reload would take the last known game off
  // the screen. The next check that reaches the server loads it again.
  protected readonly connectionLost = signal(false);
  // Only while the connection is lost: otherwise the server decides when the voting ends, not the player's clock.
  protected readonly votingTimeIsUp = signal(false);

  constructor() {
    const timerId = setInterval(() => this.check(), 10_000);
    // Without this the timer keeps sending checks after the player has left the page.
    this.destroyRef.onDestroy(() => clearInterval(timerId));
  }

  // Called by the timer every 10 s while the tasks and the voting last, also after the player's vote. The server decides
  // the phase: the first check after the task phase or the voting ends moves the game on, and the reloaded game shows it.
  // The checks also tell the server that the traitor is still here; without them it cancels the game.
  protected async check(): Promise<void> {
    if (this.checking() || this.unavailable() || !this.auth.isLoggedIn()) {
      return;
    }
    if (!this.game.hasValue()) {
      // Without a game there is nothing to check. One that failed to load is loaded again.
      if (this.game.error()) {
        this.game.reload();
      }
      return;
    }
    if (!this.active()) {
      return;
    }
    this.checking.set(true);
    // From here on a failed reload comes from the check, so it must not be explained by an earlier answer.
    this.answerSent.set(false);
    try {
      await this.playing.checkVoting(this.id());
      this.checkError.set(null);
      this.reloadGame();
    } catch (failure) {
      if (isConnectionFailure(failure)) {
        this.keepGameWithoutConnection();
        return;
      }
      // After a conflict reloading the game is enough.
      this.checkError.set(isConflict(failure) ? null : serverMessage(failure, 'Could not check the game.'));
      this.reloadGame();
    } finally {
      this.checking.set(false);
    }
  }

  // Called only after the server has answered, so the connection is back. The points to lock are reloaded too, so
  // their distances and reasons do not go stale; without the traitor's task phase they have no address and stay empty.
  private reloadGame(): void {
    this.connectionLost.set(false);
    this.votingTimeIsUp.set(false);
    this.game.reload();
    this.lockOptions.reload();
  }

  private keepGameWithoutConnection(): void {
    const voting = this.game.hasValue() ? this.game.value().voting : null;
    this.checkError.set(null);
    this.connectionLost.set(true);
    this.votingTimeIsUp.set(voting !== null && new Date(voting.endsAt) <= new Date());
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
      this.reloadGame();
      this.saved.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  // The game is checked on every click, so a task that cannot be opened because the task phase has ended also shows that
  // the phase has ended. A check, unlike a plain reload, keeps the game on screen without a connection. The
  // server's message about the failed opening stays, since it comes from the question.
  protected open(quizId: string): void {
    this.answerError.set(null);
    this.answerSent.set(false);
    this.check();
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
      this.reloadGame();
    } catch (failure) {
      this.answerError.set(serverMessage(failure, 'Could not send the answer.'));
      if (isConnectionFailure(failure)) {
        this.keepGameWithoutConnection();
      } else {
        this.reloadGame();
      }
    } finally {
      this.answering.set(false);
    }
  }

  protected choosePlayer(player: TraitorPlayerDto): void {
    this.voteError.set(null);
    this.chosenPlayer.set(player);
  }

  // A rejected vote shows the server's message above the list of players, so the player can vote again while the
  // voting lasts, and the reloaded game shows the vote, the list or the reveal. Without a connection, or when another
  // player voted at the same moment, the choice stays, so the player only confirms it again.
  protected async castVote(player: TraitorPlayerDto): Promise<void> {
    if (this.castingVote()) {
      return;
    }
    this.castingVote.set(true);
    this.voteError.set(null);
    try {
      await this.playing.castVote(this.id(), { votedForPlayerId: player.playerId });
      this.reloadGame();
    } catch (failure) {
      this.castingVote.set(false);
      if (isConnectionFailure(failure)) {
        this.keepGameWithoutConnection();
        return;
      }
      this.voteError.set(serverMessage(failure, 'Could not send the vote.'));
      if (!isConflict(failure)) {
        this.chosenPlayer.set(null);
      }
      this.reloadGame();
    }
  }

  protected cancelLeave(): void {
    this.leaveError.set(null);
    this.confirmingLeave.set(false);
  }

  // The challenge page tells whether the player left or the game was cancelled. After a rejected leaving the section
  // stays open with the server's message, and the reloaded game shows whether the player can still leave.
  protected async leave(challengeId: string): Promise<void> {
    if (this.leaving()) {
      return;
    }
    this.leaving.set(true);
    this.leaveError.set(null);
    try {
      await this.playing.leave(this.id());
      await this.router.navigate(['/games/play/social', challengeId]);
    } catch (failure) {
      this.leaving.set(false);
      this.leaveError.set(serverMessage(failure, 'Could not leave the game.'));
      if (isConnectionFailure(failure)) {
        this.keepGameWithoutConnection();
      } else {
        this.reloadGame();
      }
    }
  }

  protected choosePoint(point: TraitorLockPointDto): void {
    this.lockError.set(null);
    this.chosenPoint.set(point);
  }

  // A lock cannot be undone, so it is sent only after Confirm. A rejected lock, a conflict with another player included,
  // shows the server's message in the Sabotage section and reloads the game and the points; nothing was stored. Without
  // a connection the choice stays, so the traitor only confirms it again.
  protected async lockPoint(point: TraitorLockPointDto): Promise<void> {
    if (this.locking()) {
      return;
    }
    this.locking.set(true);
    this.lockError.set(null);
    try {
      await this.playing.lockPoint(this.id(), point.quizId);
      this.chosenPoint.set(null);
      this.reloadGame();
    } catch (failure) {
      if (isConnectionFailure(failure)) {
        this.keepGameWithoutConnection();
        return;
      }
      this.lockError.set(serverMessage(failure, 'Could not lock the point.'));
      this.chosenPoint.set(null);
      this.reloadGame();
    } finally {
      this.locking.set(false);
    }
  }

  // The end of the lock that lasts on the task's point now, from the started locks the server sends to everyone.
  protected lockedUntil(quizId: string): string | null {
    const locks = this.game.hasValue() ? this.game.value().startedLocks : [];
    return locks.find((lock) => lock.quizId === quizId && lock.isActive)?.endsAt ?? null;
  }

  // One pin per point. The player's own tasks carry their number. The other points are marked P: for the traitor all the
  // points of the game, without whose tasks they are, and for everyone those whose lock has started. While a lock lasts,
  // its point gets an L, after the number on the player's own task. A point whose quiz no longer exists gets no pin.
  private makePins(): MapLocation[] {
    if (!this.game.hasValue()) {
      return [];
    }
    const game = this.game.value();
    const pins: MapLocation[] = [];
    const add = (quizId: string, location: QuizLocationDto | null, taskNumber: number | null): void => {
      if (location === null || pins.some((pin) => pin.id === quizId)) {
        return;
      }
      const locked = game.startedLocks.some((lock) => lock.quizId === quizId && lock.isActive);
      const label = taskNumber === null ? (locked ? 'L' : 'P') : `${taskNumber}${locked ? 'L' : ''}`;
      const name = taskNumber === null ? 'Point' : `Task ${taskNumber}`;
      pins.push({
        id: quizId,
        latitude: location.latitude,
        longitude: location.longitude,
        label,
        name: locked ? `${name}, locked` : name,
      });
    };
    game.tasks.forEach((task, index) => add(task.quizId, task.location, index + 1));
    if (this.lockOptions.hasValue()) {
      this.lockOptions.value().points.forEach((point) => add(point.quizId, point.location, null));
    }
    game.startedLocks.forEach((lock) => add(lock.quizId, lock.location, null));
    return pins;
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
