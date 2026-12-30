import { Component, signal } from '@angular/core';
import { MapCircle, MapLocation, MapPoint, MapView, MapZone } from '../../shared/map/map';

@Component({
  imports: [MapView],
  selector: 'app-map-demo',
  templateUrl: './map-demo.html',
})
export class MapDemo {
  // Made-up stops, so the map can be tried without a backend.
  protected readonly locations: MapLocation[] = [
    { latitude: 45.2517, longitude: 19.8636, name: 'Petrovaradinska tvrđava', label: 'S' },
    { latitude: 45.2551, longitude: 19.8451, name: 'Trg slobode', label: '1' },
    { latitude: 45.2559, longitude: 19.851, name: 'Dunavski park', label: '2' },
    { latitude: 45.244, longitude: 19.8462, name: 'Štrand', label: '3' },
  ];

  // Coloured by how many tourists arrived; the name and the label say it too, so colour is never the only sign.
  protected readonly tonedLocations: MapLocation[] = [
    { id: 'fortress', latitude: 45.2517, longitude: 19.8636, name: 'Petrovaradinska tvrđava: 90% arrived', label: '1', tone: 'high' },
    { id: 'square', latitude: 45.2551, longitude: 19.8451, name: 'Trg slobode: 55% arrived', label: '2', tone: 'medium' },
    { id: 'beach', latitude: 45.244, longitude: 19.8462, name: 'Štrand: 20% arrived', label: '3', tone: 'low' },
  ];
  protected readonly clicked = signal<MapLocation | null>(null);

  // Reaches south past Štrand, so the view must take in the pins and the circle together.
  protected readonly searchArea: MapCircle = { latitude: 45.244, longitude: 19.8462, radiusMeters: 800 };

  // Neighbouring squares coloured by how many searches were made in them; zoom out to see the labels hide.
  protected readonly zones: MapZone[] = [
    { id: 'centre', south: 45.252, west: 19.84, north: 45.257, east: 19.847, label: '42', name: 'Centar: 42 searches', tone: 'high' },
    { id: 'park', south: 45.252, west: 19.847, north: 45.257, east: 19.854, label: '17', name: 'Dunavski park: 17 searches', tone: 'medium' },
    { id: 'beach', south: 45.241, west: 19.84, north: 45.252, east: 19.854, label: '3', name: 'Štrand: 3 searches', tone: 'low' },
  ];
  protected readonly clickedZone = signal<MapZone | null>(null);
  protected readonly zonesClickable = signal(true);
  // A click that goes through a zone picks a place, like on the rest of the map.
  protected readonly pickedThroughZone = signal<MapLocation | null>(null);

  protected togglePlannedPath(): void {
    this.showPlannedPath.update((shown) => !shown);
  }

  protected toggleZonesClickable(): void {
    this.zonesClickable.update((clickable) => !clickable);
  }

  // A made-up walk past the same stops: the tourist cut across instead of following the planned path.
  protected readonly walkedTrack: MapPoint[] = [
    { latitude: 45.2517, longitude: 19.8636 },
    { latitude: 45.2535, longitude: 19.856 },
    { latitude: 45.2551, longitude: 19.8451 },
    { latitude: 45.2565, longitude: 19.8495 },
    { latitude: 45.2559, longitude: 19.851 },
    { latitude: 45.2492, longitude: 19.8468 },
    { latitude: 45.244, longitude: 19.8462 },
  ];
  protected readonly showPlannedPath = signal(true);

  protected readonly showPath = signal(false);
  protected readonly pathLength = signal<number | null>(null);
  // Starts at Trg slobode, like an existing location being changed.
  protected readonly picked = signal<MapLocation>({ latitude: 45.2551, longitude: 19.8451 });

  protected togglePath(): void {
    this.showPath.update((shown) => !shown);
  }
}
