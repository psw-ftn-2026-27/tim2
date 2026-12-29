import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { RegistrationDto } from '../../api/games-api-types';

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-registration-details',
  styleUrl: './registration-details.scss',
  templateUrl: './registration-details.html',
})
export class RegistrationDetails {
  protected readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly registration = httpResource<RegistrationDto>(
    () => `/api/games/peak-conquest-registrations/${this.id()}`,
  );

  // The server gives the same answer for a missing registration and for one of another owner's club.
  protected readonly notFound = computed(() => {
    const error = this.registration.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected memberCount(registration: RegistrationDto): number {
    return registration.participants.filter((participant) => participant.isMember).length;
  }
}
