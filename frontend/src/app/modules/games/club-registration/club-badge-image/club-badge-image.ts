import { Component, input } from '@angular/core';
import { PeakConquestDifficulty } from '../../api/games-api-types';

// The image of a club badge. It depends only on the difficulty of the completed peak conquest.
@Component({
  selector: 'app-club-badge-image',
  styleUrl: './club-badge-image.scss',
  templateUrl: './club-badge-image.html',
})
export class ClubBadgeImage {
  readonly difficulty = input.required<PeakConquestDifficulty>();
}
