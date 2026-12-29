import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { TraitorGameDto } from '../../api/games-api-types';

@Component({
  imports: [LoginRequired, MapView, RouterLink],
  selector: 'app-traitor-game',
  styleUrl: './traitor-game.scss',
  templateUrl: './traitor-game.html',
})
export class TraitorGame {
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  // The server answers only with the asking player's role and tasks, and refuses a player who is not in the game.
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

  protected formatTime(value: string): string {
    return new Date(value).toLocaleTimeString('en-GB');
  }
}
