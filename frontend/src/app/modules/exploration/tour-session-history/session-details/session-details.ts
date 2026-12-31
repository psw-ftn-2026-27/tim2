import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UserPositionDto } from '../../../../shared/api/user-position';
import { MapLocation, MapPoint, MapTone, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourSessionDetailsDto, TourSessionKeyPointState } from '../../api/exploration-api-types';
import { formatDuration } from '../../tour-statistics/key-point-statistics-details/key-point-statistics-details';
import { formatDate } from '../my-sessions/my-sessions';
import { TourSessionHistory } from '../tour-session-history';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

// The pin colour of each key point state; the legend above the map and the list under it name
// the same states.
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

  private readonly tourSessionHistory = inject(TourSessionHistory);
  private readonly router = inject(Router);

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

  // The positions come in the order they were recorded, so the line through them is the walked track.
  protected readonly track = computed<MapPoint[]>(() => {
    const positions = this.session.hasValue() ? this.session.value().recordedPositions : [];
    return positions.map((position) => ({
      latitude: position.latitude,
      longitude: position.longitude,
    }));
  });

  // The server answers 204 while the user has no position, which arrives here as null.
  protected readonly position = httpResource<UserPositionDto | null>(() => '/api/positions/mine');

  // The link to set the position helps only when the position is what is missing.
  protected readonly positionMissing = computed(
    () => this.position.hasValue() && this.position.value() === null,
  );

  protected readonly resumeError = signal<string | null>(null);

  protected readonly stateNames = stateNames;
  protected readonly formatDate = formatDate;
  protected readonly formatDuration = formatDuration;

  // CanResume is only a hint for showing the button; the command checks the rules again.
  protected async resume(session: TourSessionDetailsDto): Promise<void> {
    this.resumeError.set(null);
    try {
      await this.tourSessionHistory.resume(session.id);
      await this.router.navigate(['/exploration/tours', session.tourId, 'run']);
    } catch (failure) {
      this.resumeError.set(serverMessage(failure, 'Could not resume the tour.'));
    }
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }
}
