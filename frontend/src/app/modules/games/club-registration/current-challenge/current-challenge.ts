import { Component, computed, input, output } from '@angular/core';
import { MapLocation, MapView } from '../../../../shared/map/map';
import {
  PlayerPeakChallengeDto,
  RegistrationAttemptDto,
  RegistrationParticipantDto,
} from '../../api/games-api-types';

@Component({
  imports: [MapView],
  selector: 'app-current-challenge',
  styleUrl: './current-challenge.scss',
  templateUrl: './current-challenge.html',
})
export class CurrentChallenge {
  readonly challenge = input.required<PlayerPeakChallengeDto>();
  readonly attempt = input.required<RegistrationAttemptDto | null>();
  readonly participants = input.required<RegistrationParticipantDto[]>();
  // An owner who was not chosen only follows the progress, without the map and the button.
  readonly isParticipant = input.required<boolean>();
  readonly isJoined = input.required<boolean>();
  readonly youAreHere = input.required<MapLocation | null>();
  readonly saving = input.required<boolean>();
  readonly saved = input.required<boolean>();
  readonly failed = input.required<boolean>();
  readonly busy = input.required<boolean>();
  readonly joinError = input.required<string | null>();
  readonly checkError = input.required<string | null>();

  readonly locationPicked = output<MapLocation>();
  readonly join = output<void>();

  // The registration is reloaded every 10 s, and the map fits its view again whenever it gets a new pin. The pin is
  // first made as text, so while it stays the same the map does not get a new one and the user's zoom stays.
  private readonly pinText = computed(() =>
    JSON.stringify([
      {
        latitude: this.challenge().location.latitude,
        longitude: this.challenge().location.longitude,
        name: this.challenge().name,
      },
    ]),
  );
  protected readonly pins = computed<MapLocation[]>(() => JSON.parse(this.pinText()));

  private readonly joinedUserIds = computed(() => this.attempt()?.joinedUserIds ?? []);
  protected readonly joinedCount = computed(() => this.joinedUserIds().length);
  protected readonly joined = computed(() =>
    this.participants().filter((participant) => this.joinedUserIds().includes(participant.userId)),
  );
  // Someone who left the club cannot join, so the team does not wait for them.
  protected readonly notJoined = computed(() =>
    this.participants().filter(
      (participant) => participant.isMember && !this.joinedUserIds().includes(participant.userId),
    ),
  );
  protected readonly wouldFillTeam = computed(
    () => this.joinedCount() + 1 >= this.challenge().requiredParticipants,
  );

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
