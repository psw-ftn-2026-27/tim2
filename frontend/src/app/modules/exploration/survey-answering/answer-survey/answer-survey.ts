import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  SurveyAnswerDto,
  TourDifficulty,
  TransportMode,
} from '../../api/exploration-api-types';
import { SurveyAnswering } from '../survey-answering';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

interface AnswerFormModel {
  easy: boolean;
  moderate: boolean;
  hard: boolean;
  tags: string;
  latitude: number | null;
  longitude: number | null;
  // An empty string is the "No transport" option of the select.
  transport: '' | TransportMode;
}

const emptyAnswer: AnswerFormModel = {
  easy: false,
  moderate: false,
  hard: false,
  tags: '',
  latitude: null,
  longitude: null,
  transport: '',
};

function splitTags(tags: string): string[] {
  return tags
    .split(',')
    .map((tag) => tag.trim())
    .filter((tag) => tag !== '');
}

@Component({
  imports: [FormField, LoginRequired, MapView, RouterLink],
  selector: 'app-answer-survey',
  styleUrl: './answer-survey.scss',
  templateUrl: './answer-survey.html',
})
export class AnswerSurvey {
  protected readonly auth = inject(Auth);

  private readonly surveyAnswering = inject(SurveyAnswering);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly answer = httpResource<SurveyAnswerDto | null>(
    () => `/api/exploration/surveys/${this.id()}/answers/mine`,
  );

  protected readonly saved = computed(() => (this.answer.hasValue() ? this.answer.value() : null));

  // The saved location as one pin for the map in the review.
  protected readonly savedLocation = computed<MapLocation[]>(() => {
    const saved = this.saved();
    return saved === null ? [] : [{ latitude: saved.latitude, longitude: saved.longitude }];
  });

  protected readonly editing = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  private readonly model = signal<AnswerFormModel>({ ...emptyAnswer });

  protected readonly form = form(this.model, (path) => {
    validate(path.easy, ({ value, valueOf }) =>
      value() || valueOf(path.moderate) || valueOf(path.hard)
        ? undefined
        : { kind: 'difficulty', message: 'Choose at least one difficulty.' },
    );
    validate(path.tags, ({ value }) =>
      splitTags(value()).length > 0
        ? undefined
        : { kind: 'tags', message: 'Enter at least one tag.' },
    );
    required(path.latitude, { message: 'Pick a location on the map.' });
  });

  protected readonly selectedLocation = computed<MapLocation | null>(() => {
    const { latitude, longitude } = this.model();
    return latitude !== null && longitude !== null ? { latitude, longitude } : null;
  });

  protected edit(answer: SurveyAnswerDto): void {
    this.error.set(null);
    this.form().reset({
      easy: answer.difficulties.includes('Easy'),
      moderate: answer.difficulties.includes('Moderate'),
      hard: answer.difficulties.includes('Hard'),
      tags: answer.tags.join(', '),
      latitude: answer.latitude,
      longitude: answer.longitude,
      transport: answer.transport ?? '',
    });
    this.editing.set(true);
  }

  protected cancel(): void {
    this.error.set(null);
    this.editing.set(false);
  }

  protected pickLocation(location: MapLocation): void {
    this.form.latitude().value.set(location.latitude);
    this.form.longitude().value.set(location.longitude);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    const values = this.model();
    if (values.latitude === null || values.longitude === null) {
      return;
    }
    const difficulties: TourDifficulty[] = [];
    if (values.easy) {
      difficulties.push('Easy');
    }
    if (values.moderate) {
      difficulties.push('Moderate');
    }
    if (values.hard) {
      difficulties.push('Hard');
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyAnswering.save(this.id(), {
        difficulties,
        tags: splitTags(values.tags),
        latitude: values.latitude,
        longitude: values.longitude,
        transport: values.transport === '' ? null : values.transport,
      });
      await this.router.navigate(['/exploration/surveys/published']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save your answer.'));
    } finally {
      this.pending.set(false);
    }
  }
}
