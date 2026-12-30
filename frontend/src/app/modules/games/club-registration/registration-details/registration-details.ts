import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapLocation } from '../../../../shared/map/map';
import { Positions } from '../../../../shared/positions/positions';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PlayerPeakChallengeDto,
  RegistrationChallengeDto,
  RegistrationDto,
} from '../../api/games-api-types';
import { ClubBadgeImage } from '../club-badge-image/club-badge-image';
import { ClubRegistration } from '../club-registration';
import { CurrentChallenge } from '../current-challenge/current-challenge';
import { PeakChallengeList } from '../peak-challenge-list/peak-challenge-list';

// The challenge the user joined, with the registration that was on screen at that moment.
interface JoinedChallenge {
  registration: RegistrationDto;
  challengeId: string;
}

// Why the user is no longer in the attempt they joined.
interface AttemptOutcome {
  challenge: RegistrationChallengeDto;
  reason: 'Solved' | 'SolvedWithoutUser' | 'Withdrawn' | 'Archived' | 'Expired' | 'Dropped';
}

// The request did not reach the server (status 0) or the server itself failed, so trying again later may help.
function isConnectionFailure(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && (failure.status === 0 || failure.status >= 500);
}

// Someone else changed the registration at the same moment, so the server stored nothing from this request.
function isConflict(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && failure.status === 409;
}

@Component({
  imports: [ClubBadgeImage, CurrentChallenge, LoginRequired, PeakChallengeList, RouterLink],
  selector: 'app-registration-details',
  styleUrl: './registration-details.scss',
  templateUrl: './registration-details.html',
})
export class RegistrationDetails {
  protected readonly auth = inject(Auth);
  private readonly clubRegistration = inject(ClubRegistration);
  private readonly positions = inject(Positions);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<string>();

  protected readonly registration = httpResource<RegistrationDto>(
    () => `/api/games/peak-conquest-registrations/${this.id()}`,
  );
  // value() throws after a failed load, so everything below reads the registration from here.
  private readonly loaded = computed<RegistrationDto | null>(() =>
    this.registration.hasValue() ? this.registration.value() : null,
  );

  // The server gives the same answer for a missing registration and for one the user may not see.
  protected readonly notFound = computed(() => {
    const error = this.registration.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  // The registration the user has already seen here. When it is not found later, the user left the team or the club
  // was deleted.
  private readonly seenRegistrationId = signal<string | null>(null);
  protected readonly noLongerInTeam = computed(
    () => this.notFound() && this.seenRegistrationId() === this.id(),
  );

  protected readonly challenges = computed<PlayerPeakChallengeDto[]>(
    () => this.loaded()?.challenges.map((item) => item.challenge) ?? [],
  );
  protected readonly currentChallenge = computed<PlayerPeakChallengeDto | null>(
    () => this.loaded()?.challenges.find((item) => item.state === 'Current')?.challenge ?? null,
  );
  // The current challenge while the server counts the user in its attempt, otherwise null.
  protected readonly joinedChallengeId = computed<string | null>(() => {
    const userId = this.auth.user()?.id;
    const joinedUserIds = this.loaded()?.currentAttempt?.joinedUserIds ?? [];
    const isJoined = userId !== undefined && joinedUserIds.includes(userId);
    return isJoined ? (this.currentChallenge()?.id ?? null) : null;
  });

  // Remembered until the user joins again or leaves the page, so the page can say how the attempt ended.
  private readonly joinedChallenge = signal<JoinedChallenge | null>(null);
  protected readonly outcome = computed<AttemptOutcome | null>(() => {
    const joined = this.joinedChallenge();
    const registration = this.loaded();
    if (joined === null || registration === null || registration.id !== joined.registration.id) {
      return null;
    }
    // Until the registration is loaded again, it does not show yet what happened after the user joined.
    if (registration === joined.registration || this.joinedChallengeId() === joined.challengeId) {
      return null;
    }
    const challenge = registration.challenges.find((item) => item.challenge.id === joined.challengeId);
    if (challenge === undefined) {
      return null;
    }
    if (challenge.state === 'Solved') {
      return { challenge, reason: challenge.hasTakenPart ? 'Solved' : 'SolvedWithoutUser' };
    }
    if (registration.state === 'Withdrawn' || registration.state === 'Archived') {
      return { challenge, reason: registration.state };
    }
    // The server keeps the attempt until its time window ends, even when nobody is in it any more.
    return { challenge, reason: registration.currentAttempt === null ? 'Expired' : 'Dropped' };
  });

  protected readonly joining = signal(false);
  protected readonly joinError = signal<string | null>(null);
  protected readonly checking = signal(false);
  protected readonly checkError = signal<string | null>(null);

  // Only a participant sets a position here. The server answers 204 while there is none, which arrives here as null.
  private readonly isParticipant = computed(() => this.loaded()?.isParticipant ?? false);
  protected readonly position = httpResource<UserPositionDto | null>(() =>
    this.isParticipant() ? '/api/positions/mine' : undefined,
  );
  protected readonly youAreHere = computed<MapLocation | null>(() => {
    const position = this.position.hasValue() ? this.position.value() : null;
    return position === null ? null : { ...position, name: 'You are here' };
  });

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly failed = signal(false);

  // The registration as it was when the owner asked to withdraw. The confirmation shows it and sends it, so the server
  // turns the owner away when something changed since then, even though the page keeps reloading.
  private readonly askedToWithdraw = signal<RegistrationDto | null>(null);
  protected readonly seenBeforeWithdraw = computed<RegistrationDto | null>(() => {
    const seen = this.askedToWithdraw();
    return seen?.id === this.id() ? seen : null;
  });
  protected readonly pending = signal(false);
  protected readonly withdrawError = signal<string | null>(null);

  // The button also waits for the reload after a command, so the owner never starts from old data.
  protected readonly busy = computed(() => this.pending() || this.registration.isLoading());

  constructor() {
    const timerId = setInterval(() => this.check(), 10_000);
    // Without this the timer keeps sending checks after the user has left the page.
    this.destroyRef.onDestroy(() => clearInterval(timerId));
  }

  protected async join(registration: RegistrationDto, challengeId: string): Promise<void> {
    if (this.joining()) {
      return;
    }
    this.joining.set(true);
    this.joinError.set(null);
    this.checkError.set(null);
    try {
      await this.clubRegistration.join(registration.id, challengeId);
      this.joinedChallenge.set({ registration, challengeId });
      this.reloadRegistration();
    } catch (failure) {
      this.joinError.set(
        isConflict(failure)
          ? 'Someone else changed the registration at the same moment. Try again.'
          : serverMessage(failure, 'Could not join the challenge.'),
      );
      // Without a connection a reload would also fail and take the registration off the screen.
      if (!isConnectionFailure(failure)) {
        this.reloadRegistration();
      }
    } finally {
      this.joining.set(false);
    }
  }

  // Called by the timer every 10 s. It sends nothing while a check is running or the user is not in an attempt.
  protected async check(): Promise<void> {
    if (this.checking() || !this.auth.isLoggedIn()) {
      return;
    }
    const registration = this.loaded();
    if (registration === null) {
      // A reload after a check may fail for a moment, so it is tried again for a user who was in an attempt.
      if (this.joinedChallenge() !== null && this.registration.error() && !this.notFound()) {
        this.registration.reload();
      }
      return;
    }
    const challengeId = this.joinedChallengeId();
    if (challengeId === null) {
      return;
    }
    this.checking.set(true);
    // Also remembers a user who joined before opening the page again.
    this.joinedChallenge.set({ registration, challengeId });
    try {
      await this.clubRegistration.check(registration.id, challengeId);
      this.checkError.set(null);
      this.reloadRegistration();
    } catch (failure) {
      if (isConnectionFailure(failure)) {
        // The last known registration stays on screen, and the next check that reaches the server loads it again.
        this.checkError.set('Could not check your position. Trying again in 10 s.');
        return;
      }
      // After a conflict reloading the registration is enough.
      this.checkError.set(
        isConflict(failure) ? null : serverMessage(failure, 'Could not check your position.'),
      );
      this.reloadRegistration();
    } finally {
      this.checking.set(false);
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
      // The number of people who joined is then fresh before the user joins too.
      this.reloadRegistration();
      // The message was about the old position.
      this.joinError.set(null);
      this.saved.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.saving.set(false);
    }
  }

  protected askToWithdraw(registration: RegistrationDto): void {
    this.withdrawError.set(null);
    this.askedToWithdraw.set(registration);
  }

  protected cancelWithdraw(): void {
    this.askedToWithdraw.set(null);
  }

  protected async withdraw(seen: RegistrationDto): Promise<void> {
    this.pending.set(true);
    try {
      await this.clubRegistration.withdraw(seen.id, {
        lastSeenConquestStatus: seen.conquestStatus,
        lastSeenSolvedChallengeCount: seen.solvedChallengeCount,
      });
    } catch (failure) {
      this.withdrawError.set(serverMessage(failure, 'Could not withdraw the registration.'));
    } finally {
      this.reloadRegistration();
      this.askedToWithdraw.set(null);
      this.pending.set(false);
    }
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected memberCount(registration: RegistrationDto): number {
    return registration.participants.filter((participant) => participant.isMember).length;
  }

  private reloadRegistration(): void {
    const seen = this.loaded();
    if (seen !== null) {
      this.seenRegistrationId.set(seen.id);
    }
    this.registration.reload();
  }
}
