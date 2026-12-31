import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { MapCircle, MapLocation } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { TraitorNeighborhoodDto } from '../../api/games-api-types';
import { QuizLocationFields } from '../../quiz-management/quiz-location-fields/quiz-location-fields';
import {
  emptySocialChallenge,
  socialChallengeFormSchema,
  toSocialChallengeDto,
} from '../social-challenge-form-schema';
import { SocialChallengeManagement } from '../social-challenge-management';
import { TraitorNeighborhood } from '../traitor-neighborhood/traitor-neighborhood';

@Component({
  imports: [FormField, QuizLocationFields, TraitorNeighborhood],
  selector: 'app-create-social-challenge',
  styleUrl: './create-social-challenge.scss',
  templateUrl: './create-social-challenge.html',
})
export class CreateSocialChallenge {
  private readonly management = inject(SocialChallengeManagement);
  private readonly router = inject(Router);

  protected readonly form = form(signal(emptySocialChallenge()), socialChallengeFormSchema);

  // The place picked on the map; null while the challenge has no location.
  protected readonly location = signal<MapLocation | null>(null);

  // The published quizzes a Traitor game would count around the picked place. No request is sent while
  // the option is off or no place is picked; a new address cancels the request for the previous place.
  protected readonly neighborhood = httpResource<TraitorNeighborhoodDto>(() => {
    const location = this.location();
    if (!this.form.offersTraitor().value() || location === null) {
      return undefined;
    }
    return (
      '/api/games/challenges/traitor-neighborhood' +
      `?latitude=${location.latitude}&longitude=${location.longitude}`
    );
  });
  protected readonly neighborhoodQuizzes = computed<MapLocation[]>(() =>
    this.neighborhood.hasValue()
      ? this.neighborhood.value().quizzes.map((quiz) => ({ ...quiz.location, name: quiz.name }))
      : [],
  );
  protected readonly neighborhoodCircle = computed<MapCircle | null>(() => {
    const location = this.location();
    return this.neighborhood.hasValue() && location !== null
      ? {
          latitude: location.latitude,
          longitude: location.longitude,
          radiusMeters: this.neighborhood.value().radiusInMeters,
        }
      : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.management.create(toSocialChallengeDto(this.form().value(), this.location()));
      await this.router.navigate(['/games/challenges']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
