import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { RegistrationDto } from '../../api/games-api-types';
import { ClubRegistration } from '../club-registration';
import { PeakChallengeList } from '../peak-challenge-list/peak-challenge-list';

@Component({
  imports: [LoginRequired, PeakChallengeList, RouterLink],
  selector: 'app-registration-details',
  styleUrl: './registration-details.scss',
  templateUrl: './registration-details.html',
})
export class RegistrationDetails {
  protected readonly auth = inject(Auth);
  private readonly clubRegistration = inject(ClubRegistration);

  readonly id = input.required<string>();

  protected readonly registration = httpResource<RegistrationDto>(
    () => `/api/games/peak-conquest-registrations/${this.id()}`,
  );

  // The server gives the same answer for a missing registration and for one the user may not see.
  protected readonly notFound = computed(() => {
    const error = this.registration.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly confirmingWithdraw = signal(false);
  protected readonly pending = signal(false);
  protected readonly withdrawError = signal<string | null>(null);

  // The buttons also wait for the reload after a command, so the owner never confirms on old data.
  protected readonly busy = computed(() => this.pending() || this.registration.isLoading());

  protected askToWithdraw(): void {
    this.withdrawError.set(null);
    this.confirmingWithdraw.set(true);
  }

  protected cancelWithdraw(): void {
    this.confirmingWithdraw.set(false);
  }

  protected async withdraw(registration: RegistrationDto): Promise<void> {
    this.pending.set(true);
    try {
      await this.clubRegistration.withdraw(registration.id, {
        lastSeenConquestStatus: registration.conquestStatus,
      });
    } catch (failure) {
      this.withdrawError.set(serverMessage(failure, 'Could not withdraw the registration.'));
    } finally {
      this.registration.reload();
      this.confirmingWithdraw.set(false);
      this.pending.set(false);
    }
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected memberCount(registration: RegistrationDto): number {
    return registration.participants.filter((participant) => participant.isMember).length;
  }
}
