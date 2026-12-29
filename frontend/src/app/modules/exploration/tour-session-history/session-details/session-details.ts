import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MapLocation, MapTone, MapView } from '../../../../shared/map/map';
import { TourSessionDetailsDto, TourSessionKeyPointState } from '../../api/exploration-api-types';
import { formatDate, formatDuration } from '../my-sessions/my-sessions';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

// The pin colour of each key point state; the list under the map names the same states.
const stateTones: Record<TourSessionKeyPointState, MapTone> = {
  Reached: 'high',
  NotReached: 'medium',
  Missed: 'low',
};

const stateNames: Record<TourSessionKeyPointState, string> = {
  Reached: 'Reached',
  NotReached: 'Not reached',
  Missed: 'Missed',
};

@Component({
  imports: [LoginRequired, MapView, RouterLink],
  selector: 'app-session-details',
  styleUrl: './session-details.scss',
  templateUrl: './session-details.html',
})
export class SessionDetails {
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly session = httpResource<TourSessionDetailsDto>(
    () => `/api/exploration/tour-sessions/${this.id()}`,
  );

  // The server answers 404 for a session that does not exist or belongs to another tourist.
  protected readonly notFound = computed(() => {
    const error = this.session.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  // The key points come in the tour's order, so the path through them is the planned path.
  // Each pin carries its order number and is coloured by its state; the mouse over it shows the state.
  // The recorded positions are not drawn yet: the map can only draw one path, through all its pins.
  protected readonly keyPointLocations = computed<MapLocation[]>(() => {
    const keyPoints = this.session.hasValue() ? this.session.value().keyPoints : [];
    return keyPoints.map((keyPoint, index) => ({
      id: keyPoint.id,
      latitude: keyPoint.latitude,
      longitude: keyPoint.longitude,
      label: `${index + 1}`,
      tone: stateTones[keyPoint.state],
      name: `${keyPoint.name}: ${stateNames[keyPoint.state]}`,
    }));
  });

  protected readonly stateNames = stateNames;
  protected readonly formatDate = formatDate;
  protected readonly formatDuration = formatDuration;

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }
}
