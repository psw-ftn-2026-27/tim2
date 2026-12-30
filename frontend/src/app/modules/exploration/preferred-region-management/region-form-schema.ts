import { SchemaPathTree, max, min, required } from '@angular/forms/signals';
import { MapCircle } from '../../../shared/map/map';
import { PreferredRegionDataDto } from '../api/exploration-api-types';

// The same bounds as RegionArea on the server; the server domain still enforces them.
const MIN_RADIUS_KM = 1;
const MAX_RADIUS_KM = 20;

const METERS_PER_KILOMETER = 1000;

// The client-only model of the region form, used by the create page and the edit form on "My regions".
export interface RegionFormModel {
  name: string;
  latitude: number | null;
  longitude: number | null;
  radiusKm: number | null;
}

export const EMPTY_REGION: RegionFormModel = {
  name: '',
  latitude: null,
  longitude: null,
  radiusKm: null,
};

export function regionFormSchema(path: SchemaPathTree<RegionFormModel>): void {
  required(path.name, { message: 'Name is required.' });
  required(path.latitude, { message: 'Pick the centre on the map.' });
  required(path.longitude, { message: 'Pick the centre on the map.' });
  required(path.radiusKm, { message: 'Radius is required.' });
  min(path.radiusKm, MIN_RADIUS_KM, { message: `Radius must be at least ${MIN_RADIUS_KM} km.` });
  max(path.radiusKm, MAX_RADIUS_KM, { message: `Radius can be at most ${MAX_RADIUS_KM} km.` });
}

// There is no circle until the centre is picked and the radius is within its bounds.
export function regionCircle(
  latitude: number | null,
  longitude: number | null,
  radiusKm: number | null,
): MapCircle | null {
  if (latitude === null || longitude === null || radiusKm === null) {
    return null;
  }
  if (radiusKm < MIN_RADIUS_KM || radiusKm > MAX_RADIUS_KM) {
    return null;
  }
  return { latitude, longitude, radiusMeters: radiusKm * METERS_PER_KILOMETER };
}

export function toRegionData(region: RegionFormModel): PreferredRegionDataDto | null {
  const { name, latitude, longitude, radiusKm } = region;
  if (latitude === null || longitude === null || radiusKm === null) {
    return null;
  }
  return { name, latitude, longitude, radiusKm };
}
