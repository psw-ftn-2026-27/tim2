import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, SchemaPathTree, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { MapCircle, MapLocation, MapTone, MapView, MapZone } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  LocationSearchAnalyticsDto,
  PriceRangeCountDto,
  SearchZoneDto,
  ZoneDetailsDto,
} from '../../api/exploration-api-types';
import { ZoneDetails } from '../zone-details/zone-details';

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

// The colour of a highlighted zone grows with its number of searches (P7). Every highlighted zone has
// at least 10 searches, so the lowest band starts there. The legend is drawn from the same list, so it
// always names what each colour means.
interface ZoneBand {
  tone: MapTone;
  minSearchCount: number;
  text: string;
}

const zoneBands: ZoneBand[] = [
  { tone: 'low', minSearchCount: 10, text: '10 to 19 searches' },
  { tone: 'medium', minSearchCount: 20, text: '20 to 49 searches' },
  { tone: 'high', minSearchCount: 50, text: '50 or more searches' },
];

// The last band whose lower bound the zone reaches; the list goes from the fewest searches up.
function zoneTone(searchCount: number): MapTone {
  const reached = zoneBands.filter((band) => searchCount >= band.minSearchCount);
  return (reached.at(-1) ?? zoneBands[0]).tone;
}

// Says what the square's colour and label mean when the mouse is over it.
function zoneName(zone: SearchZoneDto): string {
  const searches = `${zone.searchCount} searches, ${zone.averageResultCount.toFixed(1)} results on average`;
  return zone.isCovered ? `${searches}, covered by a tour` : searches;
}

function zoneKey(zone: { row: number; column: number }): string {
  return `${zone.row}:${zone.column}`;
}

@Component({
  imports: [FormField, LoginRequired, MapView, RouterLink, ZoneDetails],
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

  protected readonly zoneBands = zoneBands;

  // The highlighted and the covered zones of the area, each listed once.
  protected readonly zones = computed<SearchZoneDto[]>(() =>
    this.analytics.hasValue() ? this.analytics.value().zones : [],
  );

  // Each zone is drawn as its square with its number of searches written on it. Only a highlighted
  // zone is coloured by its number of searches; a covered zone that is not highlighted has no tone, so
  // the map draws it in the accent colour. A covered zone carries a check mark before the number, so
  // the colour is never the only sign.
  protected readonly zoneSquares = computed<MapZone[]>(() =>
    this.zones().map((zone) => ({
      id: zoneKey(zone),
      south: zone.southLatitude,
      west: zone.westLongitude,
      north: zone.northLatitude,
      east: zone.eastLongitude,
      label: zone.isCovered ? `✓${zone.searchCount}` : String(zone.searchCount),
      tone: zone.isHighlighted ? zoneTone(zone.searchCount) : undefined,
      name: zoneName(zone),
    })),
  );

  protected readonly selectedZone = signal<SearchZoneDto | null>(null);

  // The details are read for the period of the analytics they were opened from.
  protected readonly zoneDetails = httpResource<ZoneDetailsDto>(() => {
    const zone = this.selectedZone();
    const filter = this.shownFilter();
    if (zone === null || filter === null) {
      return undefined;
    }
    const params = new URLSearchParams({ from: filter.from, to: filter.to });
    return `/api/exploration/tour-location-searches/zones/${zone.row}/${zone.column}?${params}`;
  });

  // Opens the create tour page with the selected zone and the period of the shown analytics.
  protected readonly createFromZoneLink = computed<string[] | null>(() => {
    const zone = this.selectedZone();
    const filter = this.shownFilter();
    if (zone === null || filter === null) {
      return null;
    }
    return [
      '/exploration/create/from-zone',
      String(zone.row),
      String(zone.column),
      filter.from,
      filter.to,
    ];
  });

  protected selectZone(square: MapZone): void {
    const zone = this.zones().find((candidate) => zoneKey(candidate) === square.id);
    this.selectedZone.set(zone ?? null);
  }

  protected closeZoneDetails(): void {
    this.selectedZone.set(null);
  }

  protected zoneDetailsErrorMessage(): string {
    return serverMessage(this.zoneDetails.error(), 'Could not load the details of the zone.');
  }

  protected pickLocation(location: MapLocation): void {
    this.form.latitude().value.set(location.latitude);
    this.form.longitude().value.set(location.longitude);
  }

  protected show(event: Event): void {
    event.preventDefault();
    if (this.form().invalid()) {
      return;
    }
    this.selectedZone.set(null);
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
