import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapCircle, MapLocation, MapView } from '../../../../shared/map/map';
import { Positions } from '../../../../shared/positions/positions';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntProgressDto, TreasureHuntStepDto } from '../../api/games-api-types';
import { TreasureHuntSolving } from '../treasure-hunt-solving';

@Component({
  imports: [LoginRequired, MapView, RouterLink],
  selector: 'app-solve-treasure-hunt',
  styleUrl: './solve-treasure-hunt.scss',
  templateUrl: './solve-treasure-hunt.html',
})
export class SolveTreasureHunt {
  protected readonly auth = inject(Auth);
  private readonly positions = inject(Positions);
  private readonly router = inject(Router);
  private readonly solving = inject(TreasureHuntSolving);

  readonly id = input.required<string>();

  // The server derives the phase, the elapsed time and the visible photos on every load;
  // an attempt whose deadline has passed comes back as Expired.
  protected readonly progress = httpResource<TreasureHuntProgressDto>(
    () => `/api/games/treasure-hunts/${this.id()}/progress`,
  );

  // The server answers 204 while the user has no position, which arrives here as null.
  protected readonly position = httpResource<UserPositionDto | null>(() => '/api/positions/mine');

  // The pin shows the position the server keeps, so it moves only after the server confirms.
  protected readonly youAreHere = computed<MapLocation | null>(() => {
    const position = this.position.hasValue() ? this.position.value() : null;
    if (position === null) {
      return null;
    }
    return { latitude: position.latitude, longitude: position.longitude, name: 'You are here' };
  });

  // The step of the active location challenge, which holds its name and photos.
  protected readonly activeStep = computed<TreasureHuntStepDto | null>(() => {
    const progress = this.progress.hasValue() ? this.progress.value() : null;
    const active = progress?.activeLocationChallenge ?? null;
    if (progress === null || active === null) {
      return null;
    }
    return progress.steps.find((step) => step.index === active.index) ?? null;
  });

  // Only the start of the active location challenge; the server never sends where a hidden point is.
  protected readonly pins = computed<MapLocation[]>(() => {
    const progress = this.progress.hasValue() ? this.progress.value() : null;
    const active = progress?.activeLocationChallenge ?? null;
    if (active === null) {
      return [];
    }
    return [{ ...active.startLocation, name: 'Start', label: 'S' }];
  });

  // The search area around the start, drawn once the challenge is activated.
  protected readonly searchArea = computed<MapCircle | null>(() => {
    const progress = this.progress.hasValue() ? this.progress.value() : null;
    const active = progress?.activeLocationChallenge ?? null;
    if (active === null || active.searchRadiusInMeters === null) {
      return null;
    }
    return { ...active.startLocation, radiusMeters: active.searchRadiusInMeters };
  });

  // True after the answer that solved the quiz: the page shows the result until the player
  // moves on, although the reloaded progress already has the next challenge active.
  protected readonly showSolvedQuiz = signal(false);

  protected readonly confirmingAbandon = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly failed = signal(false);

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
      this.saved.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  protected async start(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.solving.start(this.id());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not start the treasure hunt.'));
    } finally {
      this.progress.reload();
      this.pending.set(false);
    }
  }

  // Answer buttons are shown only for the current question, so the question index comes from it.
  protected async answer(questionIndex: number, optionIndex: number, questionCount: number): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.solving.answer(this.id(), { questionIndex, optionIndex });
      // After the last answer a solved quiz is no longer the active step, so the page remembers to show its result.
      this.showSolvedQuiz.set(questionIndex === questionCount - 1);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the answer.'));
    } finally {
      this.progress.reload();
      this.pending.set(false);
    }
  }

  // Only hides the result of the solved quiz; the next challenge is already active on the server.
  protected nextChallenge(): void {
    this.showSolvedQuiz.set(false);
  }

  protected async retryQuiz(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.solving.retryQuiz(this.id());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not retry the quiz.'));
    } finally {
      this.progress.reload();
      this.pending.set(false);
    }
  }

  protected async activate(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.solving.activateLocationChallenge(this.id());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not activate the location challenge.'));
    } finally {
      this.progress.reload();
      this.pending.set(false);
    }
  }

  protected async check(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      // A check that finds no point also succeeds; what it found shows up in the reloaded progress.
      await this.solving.check(this.id());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not check the spot.'));
    } finally {
      this.progress.reload();
      this.pending.set(false);
    }
  }

  protected askToAbandon(): void {
    this.error.set(null);
    this.confirmingAbandon.set(true);
  }

  protected cancelAbandon(): void {
    this.confirmingAbandon.set(false);
  }

  protected async abandon(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.solving.abandon(this.id());
      // After abandoning, the player goes back to the list of challenges.
      await this.router.navigate(['/games/play']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not abandon the treasure hunt.'));
      this.progress.reload();
    } finally {
      this.confirmingAbandon.set(false);
      this.pending.set(false);
    }
  }

  protected isDiscovered(pointNumber: number): boolean {
    const progress = this.progress.hasValue() ? this.progress.value() : null;
    return progress?.activeLocationChallenge?.discoveredPointNumbers.includes(pointNumber) ?? false;
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  // Computed by the server when the page loads; the page shows no ticking clock.
  protected formatDuration(minutes: number): string {
    return `${Math.floor(minutes / 60)} h ${minutes % 60} min`;
  }
}
