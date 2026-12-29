import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ClubForRegistrationDto,
  OwnedClubDto,
  PublishedPeakConquestDto,
} from '../../api/games-api-types';
import { ClubRegistration } from '../club-registration';

@Component({
  imports: [FormField, LoginRequired, MapView, RouterLink],
  selector: 'app-published-peak-conquest-details',
  styleUrl: './published-peak-conquest-details.scss',
  templateUrl: './published-peak-conquest-details.html',
})
export class PublishedPeakConquestDetails {
  protected readonly auth = inject(Auth);
  private readonly clubRegistration = inject(ClubRegistration);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly conquest = httpResource<PublishedPeakConquestDto>(
    () => `/api/games/published-peak-conquests/${this.id()}`,
  );

  // The server gives the same answer for a missing peak conquest and for one that is not published.
  protected readonly notAvailable = computed(() => {
    const error = this.conquest.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly challengeLocations = computed<MapLocation[]>(() => {
    if (!this.conquest.hasValue()) {
      return [];
    }
    return this.conquest.value().challenges.map((challenge) => ({
      latitude: challenge.location.latitude,
      longitude: challenge.location.longitude,
      name: challenge.name,
      label: String(challenge.number),
    }));
  });

  protected readonly ownedClubs = httpResource<OwnedClubDto[]>(
    () => '/api/games/peak-conquest-registrations/clubs',
  );

  // An empty ID means that no club is chosen yet.
  private readonly clubChoice = signal({ clubId: '' });
  protected readonly clubForm = form(this.clubChoice);

  protected readonly club = httpResource<ClubForRegistrationDto>(() => {
    const clubId = this.clubChoice().clubId;
    return clubId === ''
      ? undefined
      : `/api/games/peak-conquest-registrations/clubs/${clubId}?conquestId=${this.id()}`;
  });

  private readonly checkedIds = signal<string[]>([]);

  // Only checked users who are still members, so someone who left the club drops out after a
  // reload and an invisible choice never causes another rejection.
  protected readonly participantIds = computed(() => {
    const members = this.club.hasValue() ? this.club.value().members : [];
    return members
      .map((member) => member.userId)
      .filter((userId) => this.checkedIds().includes(userId));
  });

  protected readonly pending = signal(false);
  protected readonly registerError = signal<string | null>(null);

  // The button also waits for the reload after a rejection, so it never acts on old data.
  protected readonly busy = computed(
    () => this.pending() || this.conquest.isLoading() || this.club.isLoading(),
  );

  // The checked members and the message belong to the club that was chosen before.
  protected startClubChoice(): void {
    this.checkedIds.set([]);
    this.registerError.set(null);
  }

  protected toggleParticipant(userId: string): void {
    this.checkedIds.update((ids) =>
      ids.includes(userId) ? ids.filter((id) => id !== userId) : [...ids, userId],
    );
  }

  protected async register(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.registerError.set(null);
    try {
      const registrationId = await this.clubRegistration.register({
        conquestId: this.id(),
        clubId: this.clubChoice().clubId,
        participantIds: this.participantIds(),
      });
      await this.router.navigate(['/games/play/peak-conquest-registrations', registrationId]);
    } catch (failure) {
      this.registerError.set(serverMessage(failure, 'Could not register the club.'));
      this.conquest.reload();
      this.club.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
