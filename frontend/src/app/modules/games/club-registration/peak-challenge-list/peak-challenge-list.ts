import { Component, computed, input } from '@angular/core';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { PlayerPeakChallengeDto, RegistrationChallengeDto } from '../../api/games-api-types';

@Component({
  imports: [MapView],
  selector: 'app-peak-challenge-list',
  styleUrl: './peak-challenge-list.scss',
  templateUrl: './peak-challenge-list.html',
})
export class PeakChallengeList {
  readonly challenges = input.required<PlayerPeakChallengeDto[]>();
  // Only a registration has progress; the page of a published peak conquest passes none.
  readonly progress = input<RegistrationChallengeDto[]>([]);
  readonly isParticipant = input(false);

  // The registration is reloaded every 10 s, and the map fits its view again whenever it gets new pins. The pins are
  // first made as text, so while they stay the same the map does not get new ones and the user's zoom stays.
  private readonly locationsText = computed(() =>
    JSON.stringify(
      this.challenges().map((challenge) => ({
        latitude: challenge.location.latitude,
        longitude: challenge.location.longitude,
        name: challenge.name,
        label: String(challenge.number),
      })),
    ),
  );
  protected readonly locations = computed<MapLocation[]>(() => JSON.parse(this.locationsText()));

  protected progressOf(challengeId: string): RegistrationChallengeDto | null {
    return this.progress().find((item) => item.challenge.id === challengeId) ?? null;
  }
}
