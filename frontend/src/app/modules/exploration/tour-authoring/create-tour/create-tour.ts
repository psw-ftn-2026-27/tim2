import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, min, required, validate } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { MapCircle, MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  SourceZoneDto,
  SurveyResultsDto,
  TourDifficulty,
  ZoneDetailsDto,
} from '../../api/exploration-api-types';
import { TourAuthoring } from '../tour-authoring';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

// The tags the author typed, separated by commas, without empty ones.
function tagsOf(text: string): string[] {
  return text
    .split(',')
    .map((tag) => tag.trim())
    .filter((tag) => tag !== '');
}

@Component({
  imports: [FormField, LoginRequired, MapView],
  selector: 'app-create-tour',
  styleUrl: './create-tour.scss',
  templateUrl: './create-tour.html',
})
export class CreateTour {
  protected readonly auth = inject(Auth);

  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly router = inject(Router);

  // Set only on the address create/from-survey/:surveyId; the ordinary create has no survey.
  readonly surveyId = input<string>();

  // Reads the suggestion only when the page was opened from a survey.
  protected readonly results = httpResource<SurveyResultsDto>(() => {
    const surveyId = this.surveyId();
    return surveyId ? `/api/exploration/surveys/${surveyId}/results` : undefined;
  });

  protected readonly suggestion = computed(() =>
    this.results.hasValue() ? this.results.value().tourSuggestion : null,
  );

  // The centre of the most wanted area, as one pin.
  protected readonly areaCenter = computed<MapLocation[]>(() => {
    const suggestion = this.suggestion();
    return suggestion === null
      ? []
      : [
          {
            latitude: suggestion.area.latitude,
            longitude: suggestion.area.longitude,
            name: 'Most wanted area',
          },
        ];
  });

  protected readonly area = computed<MapCircle | null>(() => {
    const suggestion = this.suggestion();
    return suggestion === null
      ? null
      : {
          latitude: suggestion.area.latitude,
          longitude: suggestion.area.longitude,
          radiusMeters: suggestion.area.radiusInMeters,
        };
  });

  // Set only on the address create/from-zone/:row/:column/:from/:to: the zone and the period of the
  // analytics the author came from. The ordinary create has no zone.
  readonly row = input<string>();
  readonly column = input<string>();
  readonly from = input<string>();
  readonly to = input<string>();

  // Reads the details of the zone only when the page was opened from a zone, for the same period.
  protected readonly zoneDetails = httpResource<ZoneDetailsDto>(() => {
    const row = this.row();
    const column = this.column();
    const from = this.from();
    const to = this.to();
    if (!row || !column || !from || !to) {
      return undefined;
    }
    const params = new URLSearchParams({ from, to });
    return `/api/exploration/tour-location-searches/zones/${row}/${column}?${params}`;
  });

  // The most searched difficulty is the first one the server returns; null when no search chose one.
  protected readonly zoneDifficulty = computed<TourDifficulty | null>(() =>
    this.zoneDetails.hasValue()
      ? (this.zoneDetails.value().mostCommonDifficulties[0]?.difficulty ?? null)
      : null,
  );

  protected readonly zoneTags = computed<string[]>(() =>
    this.zoneDetails.hasValue()
      ? this.zoneDetails.value().mostCommonTags.map((item) => item.tag)
      : [],
  );

  protected zoneDetailsErrorMessage(): string {
    return serverMessage(this.zoneDetails.error(), 'Could not load the suggestion.');
  }

  private readonly model = signal({
    name: '',
    description: '',
    difficulty: 'Easy' as TourDifficulty,
    tags: '',
    minPeople: null as number | null,
    maxPeople: null as number | null,
    price: 0,
  });

  protected readonly form = form(this.model, (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.description, { message: 'Description is required.' });
    min(path.minPeople, 1, { message: 'Minimum must be at least 1.' });
    min(path.maxPeople, 1, { message: 'Maximum must be at least 1.' });
    // The same rules the server checks, shown under their own fields instead of above the form.
    validate(path.tags, ({ value }) =>
      tagsOf(value()).length > 0 ? undefined : { kind: 'tags', message: 'Enter at least one tag.' },
    );
    validate(path.maxPeople, ({ value, valueOf }) => {
      const maxPeople = value();
      const minPeople = valueOf(path.minPeople);
      return maxPeople === null || minPeople === null || maxPeople >= minPeople
        ? undefined
        : { kind: 'groupSize', message: 'Maximum cannot be less than the minimum.' };
    });
    required(path.price, { message: 'Price is required.' });
    min(path.price, 0, { message: 'Price cannot be negative.' });
  });

  protected readonly onlyOneGroupSizeFilled = computed(
    () => (this.model().minPeople === null) !== (this.model().maxPeople === null),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Writes the suggested difficulty and tags into the form and keeps what the author already typed.
  protected useSuggestion(): void {
    const suggestion = this.suggestion();
    if (suggestion === null) {
      return;
    }
    this.form().reset({
      ...this.model(),
      difficulty: suggestion.difficulty,
      tags: suggestion.tags.join(', '),
    });
  }

  // Writes the zone's difficulty and tags into the form; a part the zone has no suggestion for
  // keeps what the author already chose.
  protected useZoneSuggestion(): void {
    const difficulty = this.zoneDifficulty();
    const tags = this.zoneTags();
    this.form().reset({
      ...this.model(),
      difficulty: difficulty ?? this.model().difficulty,
      tags: tags.length > 0 ? tags.join(', ') : this.model().tags,
    });
  }

  private sourceZone(): SourceZoneDto | null {
    const row = this.row();
    const column = this.column();
    return row && column ? { row: Number(row), column: Number(column) } : null;
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    const minPeople = this.form.minPeople().value();
    const maxPeople = this.form.maxPeople().value();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourAuthoring.create({
        name: this.form.name().value(),
        description: this.form.description().value(),
        difficulty: this.form.difficulty().value(),
        tags: tagsOf(this.form.tags().value()),
        recommendedGroupSize:
          minPeople !== null && maxPeople !== null ? { min: minPeople, max: maxPeople } : null,
        price: this.form.price().value(),
        sourceSurveyId: this.surveyId() ?? null,
        sourceZone: this.sourceZone(),
      });
      await this.router.navigate(['/exploration/mine']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the tour.'));
    } finally {
      this.pending.set(false);
    }
  }
}
