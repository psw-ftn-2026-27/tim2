import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import {
  FormField,
  SchemaPathTree,
  form,
  max,
  maxLength,
  min,
  minLength,
  required,
  validate,
} from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PeakChallengeContentDto,
  PeakChallengeDto,
  PeakConquestDto,
} from '../../api/games-api-types';
import { QuizLocationFields } from '../../quiz-management/quiz-location-fields/quiz-location-fields';
import { PeakChallengeCard } from '../peak-challenge-card/peak-challenge-card';
import { emptyPeakConquest, peakConquestFormSchema } from '../peak-conquest-form-schema';
import { PeakConquestManagement } from '../peak-conquest-management';

// The start is a time as the time input gives it (HH:mm), and the duration is in minutes.
// The location is kept apart, in its own signal, because it is picked on the map.
interface PeakChallengeFormModel {
  name: string;
  start: string;
  durationMinutes: number;
  requiredParticipants: number;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
}

function emptyPeakChallenge(): PeakChallengeFormModel {
  return {
    name: '',
    start: '',
    durationMinutes: 60,
    requiredParticipants: 2,
    rangeInMeters: 100,
    xp: 10,
    completionMessage: '',
  };
}

const wholeNumberError = { kind: 'wholeNumber', message: 'Value must be a whole number.' };

// The same limits as for an ordinary social challenge; the server domain still enforces them.
function peakChallengeFormSchema(path: SchemaPathTree<PeakChallengeFormModel>): void {
  required(path.name, { message: 'Name is required.' });
  minLength(path.name, 3, { message: 'Name must have at least 3 characters.' });
  maxLength(path.name, 60, { message: 'Name can have at most 60 characters.' });
  required(path.start, { message: 'Start time is required.' });
  required(path.durationMinutes, { message: 'Duration is required.' });
  min(path.durationMinutes, 15, { message: 'Duration must be at least 15 minutes.' });
  max(path.durationMinutes, 1439, { message: 'Duration must be shorter than 24 hours.' });
  validate(path.durationMinutes, ({ value }) =>
    value() === null || Number.isInteger(value()) ? undefined : wholeNumberError,
  );
  required(path.requiredParticipants, { message: 'Number of people is required.' });
  min(path.requiredParticipants, 2, { message: 'At least 2 people are required.' });
  max(path.requiredParticipants, 100, { message: 'At most 100 people can be required.' });
  validate(path.requiredParticipants, ({ value }) =>
    value() === null || Number.isInteger(value()) ? undefined : wholeNumberError,
  );
  required(path.rangeInMeters, { message: 'Range is required.' });
  min(path.rangeInMeters, 10, { message: 'Range must be at least 10 meters.' });
  max(path.rangeInMeters, 1000, { message: 'Range can be at most 1000 meters.' });
  validate(path.rangeInMeters, ({ value }) =>
    value() === null || Number.isInteger(value()) ? undefined : wholeNumberError,
  );
  required(path.xp, { message: 'XP is required.' });
  min(path.xp, 1, { message: 'XP must be at least 1.' });
  max(path.xp, 1000, { message: 'XP can be at most 1000.' });
  validate(path.xp, ({ value }) =>
    value() === null || Number.isInteger(value()) ? undefined : wholeNumberError,
  );
  required(path.completionMessage, { message: 'Completion message is required.' });
  maxLength(path.completionMessage, 200, {
    message: 'Completion message can have at most 200 characters.',
  });
}

// The server reads times as HH:mm:ss.
function toPeakChallengeContentDto(
  challenge: PeakChallengeFormModel,
  location: MapLocation | null,
): PeakChallengeContentDto {
  const hours = String(Math.floor(challenge.durationMinutes / 60)).padStart(2, '0');
  const minutes = String(challenge.durationMinutes % 60).padStart(2, '0');
  return {
    name: challenge.name,
    start: `${challenge.start}:00`,
    duration: `${hours}:${minutes}:00`,
    requiredParticipants: challenge.requiredParticipants,
    rangeInMeters: challenge.rangeInMeters,
    xp: challenge.xp,
    completionMessage: challenge.completionMessage,
    location: location ? { latitude: location.latitude, longitude: location.longitude } : null,
  };
}

function toPeakChallengeFormModel(challenge: PeakChallengeDto): PeakChallengeFormModel {
  const [hours, minutes] = challenge.duration.split(':').map(Number);
  return {
    name: challenge.name,
    start: challenge.start.slice(0, 5),
    durationMinutes: hours * 60 + minutes,
    requiredParticipants: challenge.requiredParticipants,
    rangeInMeters: challenge.rangeInMeters,
    xp: challenge.xp,
    completionMessage: challenge.completionMessage,
  };
}

type PeakConquestAction = 'delete' | 'publish' | 'retire' | 'archive';

function isNotFound(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && failure.status === 404;
}

@Component({
  imports: [FormField, MapView, PeakChallengeCard, QuizLocationFields, RouterLink],
  selector: 'app-peak-conquest-details',
  styleUrl: './peak-conquest-details.scss',
  templateUrl: './peak-conquest-details.html',
})
export class PeakConquestDetails {
  private readonly management = inject(PeakConquestManagement);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly conquest = httpResource<PeakConquestDto>(
    () => `/api/games/peak-conquests/${this.id()}`,
  );

  protected readonly notFound = computed(() => isNotFound(this.conquest.error()));

  // A challenge without a location has no pin, so the numbers on the map may skip.
  protected readonly challengeLocations = computed<MapLocation[]>(() => {
    if (!this.conquest.hasValue()) {
      return [];
    }
    const locations: MapLocation[] = [];
    for (const challenge of this.conquest.value().challenges) {
      if (challenge.location !== null) {
        locations.push({
          latitude: challenge.location.latitude,
          longitude: challenge.location.longitude,
          name: challenge.name,
          label: String(challenge.number),
        });
      }
    }
    return locations;
  });

  private readonly pending = signal(false);

  // The buttons also wait for the reload after a command, so they never act on the old list.
  protected readonly busy = computed(() => this.pending() || this.conquest.isLoading());

  // At most one form is open at a time.
  private readonly startedForm = signal<'conquest' | 'newChallenge' | 'editChallenge' | null>(null);

  // Only a draft can be changed, so a started form closes when a reload shows another state.
  protected readonly openForm = computed(() =>
    this.conquest.hasValue() && this.conquest.value().status === 'Draft'
      ? this.startedForm()
      : null,
  );
  protected readonly formError = signal<string | null>(null);

  protected readonly conquestForm = form(signal(emptyPeakConquest()), peakConquestFormSchema);

  protected readonly challengeForm = form(signal(emptyPeakChallenge()), peakChallengeFormSchema);

  // The place picked on the map of the challenge form; null while the challenge has no location.
  protected readonly challengeLocation = signal<MapLocation | null>(null);
  private readonly editedChallengeId = signal('');

  // Read from the loaded details, so the form's title follows a reload; null once it is removed.
  protected readonly editedChallenge = computed<PeakChallengeDto | null>(() => {
    if (!this.conquest.hasValue()) {
      return null;
    }
    const challenges = this.conquest.value().challenges;
    return challenges.find((challenge) => challenge.id === this.editedChallengeId()) ?? null;
  });

  protected readonly removingChallengeId = signal<string | null>(null);
  protected readonly challengesError = signal<string | null>(null);

  // One signal for all actions on the conquest, so two of their confirmations are never open at once.
  protected readonly confirmingAction = signal<PeakConquestAction | null>(null);
  protected readonly actionError = signal<string | null>(null);

  protected startConquestEdit(conquest: PeakConquestDto): void {
    this.clearMessagesAndConfirmations();
    this.conquestForm().reset({
      name: conquest.name,
      description: conquest.description,
      difficulty: conquest.difficulty,
    });
    this.startedForm.set('conquest');
  }

  protected startChallengeAdd(): void {
    this.clearMessagesAndConfirmations();
    this.challengeForm().reset(emptyPeakChallenge());
    this.challengeLocation.set(null);
    this.startedForm.set('newChallenge');
  }

  protected startChallengeEdit(challenge: PeakChallengeDto): void {
    this.clearMessagesAndConfirmations();
    this.challengeForm().reset(toPeakChallengeFormModel(challenge));
    this.challengeLocation.set(challenge.location);
    this.editedChallengeId.set(challenge.id);
    this.startedForm.set('editChallenge');
  }

  protected cancelForm(): void {
    this.startedForm.set(null);
    this.formError.set(null);
  }

  protected async saveConquest(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.formError.set(null);
    try {
      await this.management.update(this.id(), this.conquestForm().value());
      this.startedForm.set(null);
    } catch (failure) {
      this.formError.set(serverMessage(failure, 'Could not update the peak conquest.'));
    } finally {
      this.conquest.reload();
      this.pending.set(false);
    }
  }

  protected async saveChallenge(event: Event): Promise<void> {
    event.preventDefault();
    const dto = toPeakChallengeContentDto(this.challengeForm().value(), this.challengeLocation());
    this.pending.set(true);
    this.formError.set(null);
    try {
      if (this.openForm() === 'editChallenge') {
        await this.management.updateChallenge(this.id(), this.editedChallengeId(), dto);
      } else {
        await this.management.addChallenge(this.id(), dto);
      }
      this.startedForm.set(null);
    } catch (failure) {
      const message = serverMessage(failure, 'Could not save the challenge.');
      if (isNotFound(failure)) {
        // The challenge no longer exists, so there is nowhere to save what was entered.
        this.startedForm.set(null);
        this.challengesError.set(message);
      } else {
        this.formError.set(message);
      }
    } finally {
      this.conquest.reload();
      this.pending.set(false);
    }
  }

  protected async moveChallengeUp(challengeId: string): Promise<void> {
    this.clearMessagesAndConfirmations();
    this.pending.set(true);
    try {
      await this.management.moveChallengeUp(this.id(), challengeId);
    } catch (failure) {
      this.challengesError.set(serverMessage(failure, 'Could not move the challenge.'));
    } finally {
      this.conquest.reload();
      this.pending.set(false);
    }
  }

  protected async moveChallengeDown(challengeId: string): Promise<void> {
    this.clearMessagesAndConfirmations();
    this.pending.set(true);
    try {
      await this.management.moveChallengeDown(this.id(), challengeId);
    } catch (failure) {
      this.challengesError.set(serverMessage(failure, 'Could not move the challenge.'));
    } finally {
      this.conquest.reload();
      this.pending.set(false);
    }
  }

  protected askToRemoveChallenge(challengeId: string): void {
    this.clearMessagesAndConfirmations();
    this.removingChallengeId.set(challengeId);
  }

  protected cancelRemoveChallenge(): void {
    this.removingChallengeId.set(null);
  }

  protected async removeChallenge(challengeId: string): Promise<void> {
    this.pending.set(true);
    try {
      await this.management.removeChallenge(this.id(), challengeId);
    } catch (failure) {
      this.challengesError.set(serverMessage(failure, 'Could not remove the challenge.'));
    } finally {
      this.removingChallengeId.set(null);
      this.conquest.reload();
      this.pending.set(false);
    }
  }

  protected askToConfirm(action: PeakConquestAction): void {
    this.clearMessagesAndConfirmations();
    this.confirmingAction.set(action);
  }

  protected cancelConfirm(): void {
    this.confirmingAction.set(null);
  }

  protected async confirm(action: PeakConquestAction, conquest: PeakConquestDto): Promise<void> {
    this.pending.set(true);
    try {
      if (action === 'delete') {
        await this.management.delete(this.id());
        await this.router.navigate(['/games/peak-conquests']);
        return;
      }
      if (action === 'publish') {
        // Sent exactly as the server gave it: a Date keeps only milliseconds, so the server
        // would think that the conquest was changed.
        await this.management.publish(this.id(), { lastSeenChangeAt: conquest.lastChangedAt });
      } else if (action === 'retire') {
        await this.management.retire(this.id());
      } else {
        await this.management.archive(this.id());
      }
      this.conquest.reload();
    } catch (failure) {
      this.actionError.set(serverMessage(failure, `Could not ${action} the peak conquest.`));
      this.conquest.reload();
    } finally {
      this.confirmingAction.set(null);
      this.pending.set(false);
    }
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  private clearMessagesAndConfirmations(): void {
    this.formError.set(null);
    this.challengesError.set(null);
    this.actionError.set(null);
    this.removingChallengeId.set(null);
    this.confirmingAction.set(null);
  }
}
