import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, SchemaPathTree, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { MapCircle, MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { LocationSearchAnalyticsDto, PriceRangeCountDto } from '../../api/exploration-api-types';

// The client-only model of the form: the area (a picked point and a radius) and the period.
// Dates are yyyy-MM-dd, as the date input gives them and the server reads them.
interface AnalyticsFilterModel {
  latitude: number | null;
  longitude: number | null;
  radiusKm: number | null;
  from: string;
  to: string;
}

const noPointError = { kind: 'noPoint', message: 'Click on the map to pick a point.' };

const positiveRadiusError = {
  kind: 'positiveRadius',
  message: 'Radius must be a positive number of kilometres.',
};

const periodEndsBeforeItStartsError = {
  kind: 'periodEndsBeforeItStarts',
  message: 'The end date cannot be before the start date.',
};

const periodLongerThanAYearError = {
  kind: 'periodLongerThanAYear',
  message: 'The period can last at most one year.',
};

function analyticsFilterSchema(path: SchemaPathTree<AnalyticsFilterModel>): void {
  validate(path.latitude, ({ value }) => (value() !== null ? undefined : noPointError));
  validate(path.radiusKm, ({ value }) => {
    const radius = value();
    return radius !== null && radius > 0 ? undefined : positiveRadiusError;
  });
  required(path.from, { message: 'Start date is required.' });
  required(path.to, { message: 'End date is required.' });
  // Dates in yyyy-MM-dd compare correctly as text.
  validate(path.to, ({ value, valueOf }) => {
    const from = valueOf(path.from);
    return from === '' || value() === '' || value() >= from
      ? undefined
      : periodEndsBeforeItStartsError;
  });
  // The same date a year later is already outside the period; the server checks this too.
  validate(path.to, ({ value, valueOf }) => {
    const from = valueOf(path.from);
    if (from === '' || value() === '') {
      return undefined;
    }
    const sameDateAYearLater = `${Number(from.slice(0, 4)) + 1}${from.slice(4)}`;
    return value() < sameDateAYearLater ? undefined : periodLongerThanAYearError;
  });
}

@Component({
  imports: [FormField, LoginRequired, MapView, RouterLink],
  selector: 'app-location-search-analytics',
  styleUrl: './location-search-analytics.scss',
  templateUrl: './location-search-analytics.html',
})
export class LocationSearchAnalytics {
  protected readonly auth = inject(Auth);

  private readonly model = signal<AnalyticsFilterModel>({
    latitude: null,
    longitude: null,
    radiusKm: null,
    from: '',
    to: '',
  });

  protected readonly form = form(this.model, analyticsFilterSchema);

  protected readonly selectedLocation = computed<MapLocation | null>(() => {
    const { latitude, longitude } = this.model();
    return latitude !== null && longitude !== null ? { latitude, longitude } : null;
  });

  // The chosen area, drawn as soon as a point is picked and the radius is valid.
  protected readonly area = computed<MapCircle | null>(() => {
    const { latitude, longitude, radiusKm } = this.model();
    if (latitude === null || longitude === null || radiusKm === null || radiusKm <= 0) {
      return null;
    }
    return { latitude, longitude, radiusMeters: radiusKm * 1000 };
  });

  // The analytics load for the filter last shown, not on every change in the form.
  private readonly shownFilter = signal<AnalyticsFilterModel | null>(null);

  protected readonly analytics = httpResource<LocationSearchAnalyticsDto>(() => {
    const filter = this.shownFilter();
    if (filter === null) {
      return undefined;
    }
    const params = new URLSearchParams({
      latitude: String(filter.latitude),
      longitude: String(filter.longitude),
      radiusKm: String(filter.radiusKm),
      from: filter.from,
      to: filter.to,
    });
    return `/api/exploration/tour-location-searches/analytics?${params}`;
  });

  protected pickLocation(location: MapLocation): void {
    this.form.latitude().value.set(location.latitude);
    this.form.longitude().value.set(location.longitude);
  }

  protected show(event: Event): void {
    event.preventDefault();
    if (this.form().invalid()) {
      return;
    }
    this.shownFilter.set(this.model());
  }

  protected errorMessage(): string {
    return serverMessage(this.analytics.error(), 'Could not load the location search analytics.');
  }

  protected priceRangeLabel(range: PriceRangeCountDto): string {
    if (range.minPrice === null) {
      return `Up to ${range.maxPrice} EC`;
    }
    if (range.maxPrice === null) {
      return `${range.minPrice} EC or more`;
    }
    return `${range.minPrice} to ${range.maxPrice} EC`;
  }
}
