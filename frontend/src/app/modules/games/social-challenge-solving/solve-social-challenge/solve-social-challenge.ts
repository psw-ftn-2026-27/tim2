import { httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { Positions } from '../../../../shared/positions/positions';
import { serverMessage } from '../../../../shared/util/server-message';
import { SocialChallengeProgressDto, TraitorOfferDto } from '../../api/games-api-types';
import { SocialChallengeSolving } from '../social-challenge-solving';

@Component({
  imports: [LoginRequired, MapView, RouterLink],
  selector: 'app-solve-social-challenge',
  styleUrl: './solve-social-challenge.scss',
  templateUrl: './solve-social-challenge.html',
})
export class SolveSocialChallenge {
  protected readonly auth = inject(Auth);
  private readonly positions = inject(Positions);
  private readonly solving = inject(SocialChallengeSolving);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<string>();

  // The server shows the run as the last check left it, so the page loads it again after every check.
  protected readonly progress = httpResource<SocialChallengeProgressDto>(
    () => `/api/games/challenges/${this.id()}/progress`,
  );

  // The server answers 204 when there is no Traitor offer or the player declined it, which arrives here as null.
  protected readonly offer = httpResource<TraitorOfferDto | null>(
    () => `/api/games/traitor-games/offer?challengeId=${this.id()}`,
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

  protected readonly challengePins = computed<MapLocation[]>(() => {
    const progress = this.progress.hasValue() ? this.progress.value() : null;
    if (progress === null || progress.location === null) {
      return [];
    }
    return [
      { latitude: progress.location.latitude, longitude: progress.location.longitude, name: progress.name },
    ];
  });

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly failed = signal(false);

  protected readonly inRun = computed(
    () => this.progress.hasValue() && this.progress.value().state === 'InRun',
  );

  protected readonly checking = signal(false);
  protected readonly error = signal<string | null>(null);

  // The Traitor section under the result. A game that started without the player is not shown, whatever its phase,
  // because only players who accepted get the link to it. An open or failed offer has not started, so it is shown.
  protected readonly shownOffer = computed<TraitorOfferDto | null>(() => {
    const offer = this.offer.hasValue() ? this.offer.value() : null;
    if (offer === null) {
      return null;
    }
    const hasStarted = offer.status !== 'Offered' && offer.status !== 'Failed';
    return hasStarted && offer.response !== 'Accepted' ? null : offer;
  });

  // A cancelled game is shown as cancelled to everyone, also to a player who left it before.
  protected readonly leftGame = computed(() => {
    const offer = this.shownOffer();
    return offer !== null && offer.status !== 'Cancelled' && offer.hasLeft;
  });

  protected readonly answering = signal(false);
  protected readonly checkingOffer = signal(false);
  protected readonly offerError = signal<string | null>(null);
  // Kept apart from offerError, so a successful check does not clear the message of a rejected answer.
  protected readonly offerCheckError = signal<string | null>(null);
  // Shown only while the offer is open: after another page started or ended it, no check is sent to clear the message.
  protected readonly shownOfferCheckError = computed(() =>
    this.shownOffer()?.status === 'Offered' ? this.offerCheckError() : null,
  );

  constructor() {
    const timerId = setInterval(() => {
      this.check();
      this.checkOffer();
    }, 10_000);
    // Without this the timer keeps sending checks after the player has left the page.
    this.destroyRef.onDestroy(() => clearInterval(timerId));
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
      this.saved.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  // Called by the timer every 10 s. It sends nothing while a check is running or the player is not in an active run,
  // so a finished run sends no more checks. A rejected check reloads the progress too, so the page shows the new state.
  protected async check(): Promise<void> {
    if (this.checking() || !this.inRun() || !this.auth.isLoggedIn()) {
      return;
    }
    this.checking.set(true);
    try {
      await this.solving.check(this.id());
      this.error.set(null);
    } catch (failure) {
      // Shown above the counter; the timer keeps going and the next successful check clears it.
      this.error.set(serverMessage(failure, 'Could not check the run.'));
    } finally {
      // The check that solves the run is the one that creates the offer, so the offer is loaded again too.
      this.progress.reload();
      this.offer.reload();
      this.checking.set(false);
    }
  }

  protected async accept(gameId: string): Promise<void> {
    await this.answer(() => this.solving.acceptTraitorGame(gameId), 'Could not accept the offer.');
  }

  protected async decline(gameId: string): Promise<void> {
    await this.answer(() => this.solving.declineTraitorGame(gameId), 'Could not decline the offer.');
  }

  // A rejected answer (out of range, another game, 409) shows the server's message. The offer is loaded again either way,
  // so the buttons stay only while the offer is open and the player has not answered, and a started or failed game shows.
  private async answer(send: () => Promise<void>, fallback: string): Promise<void> {
    if (this.answering()) {
      return;
    }
    this.answering.set(true);
    try {
      await send();
      this.offerError.set(null);
    } catch (failure) {
      this.offerError.set(serverMessage(failure, fallback));
    } finally {
      this.offer.reload();
      this.answering.set(false);
    }
  }

  // Called by the timer every 10 s while the offer is open; a player who declined gets no offer back, so sends nothing,
  // and a started or failed game sends nothing more. The first check after the offer ends starts the game
  // or ends the offer. A failed check (409 included) shows a message, and the next successful check clears it.
  protected async checkOffer(): Promise<void> {
    const offer = this.offer.hasValue() ? this.offer.value() : null;
    if (this.checkingOffer() || offer === null || offer.status !== 'Offered' || !this.auth.isLoggedIn()) {
      return;
    }
    this.checkingOffer.set(true);
    try {
      await this.solving.checkTraitorGame(offer.gameId);
      this.offerCheckError.set(null);
    } catch (failure) {
      this.offerCheckError.set(serverMessage(failure, 'Could not check the offer.'));
    } finally {
      this.offer.reload();
      this.checkingOffer.set(false);
    }
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected formatClock(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
