import { Component, ElementRef, computed, effect, input, output, signal, viewChild } from '@angular/core';
import L from 'leaflet';
import 'leaflet-routing-machine';

// A closed set of pin colours; each one is a token, so a page cannot pass any colour it likes.
export type MapTone = 'low' | 'medium' | 'high';

export interface MapLocation {
  latitude: number;
  longitude: number;
  name?: string;
  // A short mark written on the pin itself, such as "S" or "1", so pins can be told apart.
  label?: string;
  // Colours the pin. The colour is never the only sign: a toned pin always has a label written on it,
  // and its name says what the colour means.
  tone?: MapTone;
  // Lets the page tell which of its locations was clicked; the map only passes it back.
  id?: string;
}

// An area drawn on the map, such as the place where a hidden location must be searched for.
export interface MapCircle {
  latitude: number;
  longitude: number;
  radiusMeters: number;
}

// One point of the way a tourist actually walked, in the order it was recorded.
export interface MapPoint {
  latitude: number;
  longitude: number;
}

// A part of the map drawn as a square, such as an area with the number of searches made in it.
export interface MapZone {
  // Lets the page tell which of its zones was clicked; the map only passes it back.
  id: string;
  south: number;
  west: number;
  north: number;
  east: number;
  // A short mark written in the middle of the square, such as a number, so zones can be told apart.
  label: string;
  // Shows when the mouse is over the zone and says what its colour and label mean.
  name?: string;
  tone?: MapTone;
}

const NOVI_SAD: L.LatLngTuple = [45.2551, 19.8451];
const TILES_URL = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const TILES_ATTRIBUTION =
  '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';
const WALKING_ROUTES_URL = 'https://routing.openstreetmap.de/routed-foot/route/v1';
// A walk through a city comes back in a second or two; after this long the server is not answering.
const ROUTING_TIMEOUT_MS = 10_000;

// The marker images are copied to /leaflet by angular.json.
const PIN = new L.Icon.Default({ imagePath: 'leaflet/' });
const LABEL_SIZE = 28;
// The planned path is the routing library's solid red line; the walked track is a dotted line
// in the accent colour, so the two differ in shape as well as in colour.
const TRACK_WEIGHT = 4;
const TRACK_DASHES = '1 8';
const ZONE_LABEL_WIDTH = 36;
const ZONE_LABEL_HEIGHT = 24;
// Zone labels lie above the zones (overlayPane, 400) and below the pins (markerPane, 600),
// so a pin is never hidden under a label and can still be clicked.
const ZONE_LABEL_PANE = 'zoneLabels';
const ZONE_LABEL_PANE_Z_INDEX = '450';

// Leaflet draws the pin outside the component, so its look is the global class .map-label,
// and a tone adds .map-label--<tone>.
function labeledPin(label: string, tone: MapTone | undefined): L.DivIcon {
  const text = document.createElement('span');
  // textContent, not HTML, so a label is always shown as plain text.
  text.textContent = label;
  return L.divIcon({
    className: tone ? `map-label map-label--${tone}` : 'map-label',
    html: text,
    iconSize: [LABEL_SIZE, LABEL_SIZE],
    tooltipAnchor: [LABEL_SIZE / 2, 0],
  });
}

// Like a pin's label, the zone's label is the global class .map-zone-label and plain text.
function zoneLabel(label: string): L.DivIcon {
  const text = document.createElement('span');
  text.textContent = label;
  return L.divIcon({
    className: 'map-zone-label',
    html: text,
    iconSize: [ZONE_LABEL_WIDTH, ZONE_LABEL_HEIGHT],
  });
}

// A label fits when the square on screen is at least as wide and as tall as the label.
function labelFits(map: L.Map, bounds: L.LatLngBounds): boolean {
  const topLeft = map.latLngToLayerPoint(bounds.getNorthWest());
  const bottomRight = map.latLngToLayerPoint(bounds.getSouthEast());
  return bottomRight.x - topLeft.x >= ZONE_LABEL_WIDTH && bottomRight.y - topLeft.y >= ZONE_LABEL_HEIGHT;
}

function sameStops(first: L.LatLng[], second: L.LatLng[]): boolean {
  return first.length === second.length && first.every((stop, index) => stop.equals(second[index]));
}

@Component({
  selector: 'app-map',
  styleUrl: './map.scss',
  templateUrl: './map.html',
})
export class MapView {
  readonly locations = input<MapLocation[]>([]);
  readonly showPath = input(false);
  readonly pickLocation = input(false);
  readonly selectedLocation = input<MapLocation | null>(null);
  readonly circle = input<MapCircle | null>(null);
  readonly zones = input<MapZone[]>([]);
  // Off, a zone is only drawn: a click inside it reaches the map as if the zone were not there.
  readonly zonesClickable = input(true);
  readonly track = input<MapPoint[]>([]);

  readonly pathLength = output<number | null>();
  readonly locationPicked = output<MapLocation>();
  readonly locationClicked = output<MapLocation>();
  readonly zoneClicked = output<MapZone>();

  protected readonly loadingPath = signal(false);
  protected readonly routingFailed = signal(false);
  private readonly mapElement = viewChild.required<ElementRef<HTMLElement>>('map');
  private readonly map = signal<L.Map | null>(null);
  private path: L.Routing.Control | null = null;
  // A new Leaflet map shows no place until its view is set for the first time.
  private hasView = false;

  // Compared by coordinates, so a new array with the same stops does not ask the server again.
  private readonly stops = computed(
    () => this.locations().map((location) => L.latLng(location.latitude, location.longitude)),
    { equal: sameStops },
  );

  constructor() {
    // Leaflet draws outside the component tree, so effects hand the signal inputs over to it.
    effect((onCleanup) => {
      const map = L.map(this.mapElement().nativeElement);
      L.tileLayer(TILES_URL, { attribution: TILES_ATTRIBUTION }).addTo(map);
      const labelPane = map.createPane(ZONE_LABEL_PANE);
      labelPane.style.zIndex = ZONE_LABEL_PANE_Z_INDEX;
      // A click on a label goes through to its zone.
      labelPane.style.pointerEvents = 'none';
      this.hasView = false;
      this.map.set(map);
      onCleanup(() => {
        // The path is drawn on the map, so it goes first.
        this.removePath();
        map.remove();
      });
    });

    effect((onCleanup) => {
      const map = this.map();
      if (map === null) {
        return;
      }

      const circle = this.circle();
      const zones = this.zones();
      const track = this.track();
      const pins = this.locations().map((location) => {
        // The default pin is an image that cannot be coloured, so a toned pin is drawn like a labeled one.
        const icon = location.label || location.tone ? labeledPin(location.label ?? '', location.tone) : PIN;
        // Leaflet keeps a click on a pin from reaching the map, so it never picks a new location too.
        const pin = L.marker([location.latitude, location.longitude], { icon, bubblingMouseEvents: false });
        if (location.name) {
          pin.bindTooltip(location.name);
        }
        // The page gets back the object it passed, id included.
        pin.on('click', () => this.locationClicked.emit(location));
        return pin.addTo(map);
      });

      // The view takes in every pin, the whole circle and every zone, so none starts off screen.
      const view = L.latLngBounds(pins.map((pin) => pin.getLatLng()));
      if (circle !== null) {
        // toBounds takes the width of the square around the circle, which is twice the radius.
        view.extend(L.latLng(circle.latitude, circle.longitude).toBounds(circle.radiusMeters * 2));
      }
      zones.forEach((zone) => view.extend(L.latLngBounds([zone.south, zone.west], [zone.north, zone.east])));
      track.forEach((point) => view.extend(L.latLng(point.latitude, point.longitude)));

      // With nothing to fit, a map that already shows a place stays there; only a new one starts at Novi Sad.
      if (view.isValid()) {
        map.fitBounds(view, {
          maxZoom: 16,
          padding: [32, 32],
        });
        this.hasView = true;
      } else if (!this.hasView) {
        map.setView(NOVI_SAD, 13);
        this.hasView = true;
      }

      onCleanup(() => pins.forEach((pin) => pin.remove()));
    });

    effect((onCleanup) => {
      const map = this.map();
      const circle = this.circle();
      if (map === null || circle === null) {
        return;
      }

      const accent = getComputedStyle(this.mapElement().nativeElement)
        .getPropertyValue('--color-accent')
        .trim();
      const area = L.circle([circle.latitude, circle.longitude], {
        className: 'map-circle',
        color: accent,
        fillColor: accent,
        fillOpacity: 0.15,
        radius: circle.radiusMeters,
        // A click inside the circle goes through to the map, so picking a place still works there.
        interactive: false,
      }).addTo(map);

      onCleanup(() => area.remove());
    });

    effect((onCleanup) => {
      const map = this.map();
      if (map === null) {
        return;
      }

      // Leaflet takes a colour value, not a CSS variable, so each token is read from the page.
      const style = getComputedStyle(this.mapElement().nativeElement);
      // Only the zones are drawn again when this changes; the view is fitted elsewhere, so it stays where it is.
      const clickable = this.zonesClickable();
      const drawn = this.zones().map((zone) => {
        const colour = style.getPropertyValue(zone.tone ? `--color-map-${zone.tone}` : '--color-accent').trim();
        const bounds = L.latLngBounds([zone.south, zone.west], [zone.north, zone.east]);
        // Like a pin, a zone keeps its click from reaching the map, so it never picks a new location too.
        const square = L.rectangle(bounds, {
          className: 'map-zone',
          color: colour,
          fillColor: colour,
          fillOpacity: 0.25,
          weight: 1,
          // A zone that takes no click lets it through to the map, so picking a place works inside it.
          interactive: clickable,
          bubblingMouseEvents: false,
        });
        if (clickable) {
          // A tooltip needs the mouse over the zone, which a zone that takes no click never gets.
          if (zone.name) {
            square.bindTooltip(zone.name);
          }
          // The page gets back the object it passed, id included.
          square.on('click', () => this.zoneClicked.emit(zone));
        }
        square.addTo(map);
        const label = L.marker(bounds.getCenter(), {
          icon: zoneLabel(zone.label),
          interactive: false,
          keyboard: false,
          pane: ZONE_LABEL_PANE,
        });
        return { bounds, square, label };
      });

      // When the map zooms out, neighbouring labels would cover each other, so a label shows
      // only while its square on screen is big enough to hold it, and comes back on zooming in.
      // The map may get its first view only after this runs, so a late call for old zones does nothing.
      let current = true;
      const placeLabels = () =>
        drawn.forEach(({ bounds, label }) => {
          if (!current) {
            return;
          }
          if (!labelFits(map, bounds)) {
            label.remove();
          } else if (!map.hasLayer(label)) {
            label.addTo(map);
          }
        });
      map.whenReady(placeLabels);
      map.on('zoomend', placeLabels);

      onCleanup(() => {
        current = false;
        map.off('zoomend', placeLabels);
        drawn.forEach(({ square, label }) => {
          square.remove();
          label.remove();
        });
      });
    });

    // The walked track is drawn as it is, straight from point to point, so it needs no server
    // and stays on the map whether or not the planned path could be found.
    effect((onCleanup) => {
      const map = this.map();
      const track = this.track();
      if (map === null || track.length < 2) {
        return;
      }

      const accent = getComputedStyle(this.mapElement().nativeElement)
        .getPropertyValue('--color-accent')
        .trim();
      const line = L.polyline(
        track.map((point) => L.latLng(point.latitude, point.longitude)),
        {
          className: 'map-track',
          color: accent,
          weight: TRACK_WEIGHT,
          dashArray: TRACK_DASHES,
          // A click on the line goes through to the map, so picking a place still works there.
          interactive: false,
        },
      ).addTo(map);

      onCleanup(() => line.remove());
    });

    // A click only reports the place; the page keeps it and passes it back as selectedLocation.
    effect((onCleanup) => {
      const map = this.map();
      if (map === null || !this.pickLocation()) {
        return;
      }

      // After the map is panned past the date line, Leaflet reports longitudes outside
      // -180..180; wrap() brings the clicked place back into that range.
      const pick = (event: L.LeafletMouseEvent) => {
        const place = event.latlng.wrap();
        this.locationPicked.emit({ latitude: place.lat, longitude: place.lng });
      };
      map.on('click', pick);
      onCleanup(() => map.off('click', pick));
    });

    // The picked pin moves only when the page passes a new location, and the view stays where it is.
    effect((onCleanup) => {
      const map = this.map();
      const selected = this.selectedLocation();
      if (map === null || selected === null) {
        return;
      }

      // Leaflet takes a colour value, not a CSS variable, so the token is read from the page.
      const accent = getComputedStyle(this.mapElement().nativeElement)
        .getPropertyValue('--color-accent')
        .trim();
      const pin = L.circleMarker([selected.latitude, selected.longitude], {
        className: 'picked-pin',
        color: accent,
        fillColor: accent,
        fillOpacity: 0.5,
        radius: 10,
        // A click on the pin goes through to the map, so it picks that place like any other.
        interactive: false,
      });
      // The pin takes no hover, so its name stays on show instead of waiting for the mouse.
      if (selected.name) {
        pin.bindTooltip(selected.name, { permanent: true });
      }
      pin.addTo(map);

      // When editing a place far away, the pin would start off screen; after a click it is already in view.
      if (!map.getBounds().contains(pin.getLatLng())) {
        map.panTo(pin.getLatLng());
      }

      onCleanup(() => pin.remove());
    });

    effect((onCleanup) => {
      const map = this.map();
      if (map === null) {
        return;
      }

      // Until a new path is drawn there is no length, so the page never keeps an old one.
      const stops = this.stops();
      this.loadingPath.set(false);
      this.routingFailed.set(false);
      this.pathLength.emit(null);
      if (!this.showPath() || stops.length < 2) {
        return;
      }

      // An answer that arrives after the stops changed or the page closed belongs to an old
      // path, so it is dropped before it reaches the routing library.
      let current = true;
      const walkingRoutes = L.Routing.osrmv1({
        serviceUrl: WALKING_ROUTES_URL,
        profile: 'foot',
        timeout: ROUTING_TIMEOUT_MS,
      });
      const router: L.Routing.IRouter = {
        route: (waypoints, callback, context, options) =>
          walkingRoutes.route(
            waypoints,
            (error?: L.Routing.IError, routes?: L.Routing.IRoute[]) => {
              if (current) {
                callback.call(context, error, routes);
              }
            },
            context,
            options,
          ),
      };

      const path = L.Routing.control({
        router,
        plan: L.Routing.plan(stops, { createMarker: () => false, draggableWaypoints: false }),
        addWaypoints: false,
        fitSelectedRoutes: false,
        show: false,
      });

      path.on('routesfound', (event) => {
        this.loadingPath.set(false);
        this.pathLength.emit(event.routes[0].summary.totalDistance / 1000);
      });
      path.on('routingerror', () => {
        this.loadingPath.set(false);
        this.routingFailed.set(true);
        this.pathLength.emit(null);
      });
      this.loadingPath.set(true);
      path.addTo(map);
      this.path = path;

      // The pins already name the stops, so the turn-by-turn panel stays out of the map.
      const panel = path.getContainer();
      if (panel) {
        panel.style.display = 'none';
      }

      onCleanup(() => {
        current = false;
        this.removePath();
      });
    });
  }

  private removePath(): void {
    this.path?.remove();
    this.path = null;
  }
}
