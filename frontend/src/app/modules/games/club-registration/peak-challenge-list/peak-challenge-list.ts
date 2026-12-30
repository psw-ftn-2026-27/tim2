import { Component, computed, input } from '@angular/core';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { PlayerPeakChallengeDto } from '../../api/games-api-types';

@Component({
  imports: [MapView],
  selector: 'app-peak-challenge-list',
  styleUrl: './peak-challenge-list.scss',
  templateUrl: './peak-challenge-list.html',
})
export class PeakChallengeList {
  readonly challenges = input.required<PlayerPeakChallengeDto[]>();

  protected readonly locations = computed<MapLocation[]>(() =>
    this.challenges().map((challenge) => ({
      latitude: challenge.location.latitude,
      longitude: challenge.location.longitude,
      name: challenge.name,
      label: String(challenge.number),
    })),
  );
}
