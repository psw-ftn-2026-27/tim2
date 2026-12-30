import { ComponentFixture, TestBed } from '@angular/core/testing';
import L from 'leaflet';
import { MapCircle, MapLocation, MapPoint, MapView, MapZone } from './map';

const FORTRESS: MapLocation = {
  latitude: 45.2517,
  longitude: 19.8636,
  name: 'Petrovaradinska tvrđava',
};
const SQUARE: MapLocation = { latitude: 45.2551, longitude: 19.8451, name: 'Trg slobode' };
const PARK: MapLocation = { latitude: 45.2559, longitude: 19.851, name: 'Dunavski park' };
const BEACH: MapLocation = { latitude: 45.244, longitude: 19.8462, name: 'Štrand' };

// Stands in for the walking-route server, so no test touches the network.
class FakeRouter {
  fails = false;
  // While holding, answers wait in `held` until a test releases them, like a slow server.
  holding = false;
  held: (() => void)[] = [];
  distance = 3200;
  calls = 0;
  receivedStops: L.LatLng[] = [];

  async route(
    waypoints: L.Routing.Waypoint[],
    callback: (error?: unknown, routes?: unknown[]) => void,
    context?: object,
  ) {
    this.calls++;
    const stops = waypoints.map((waypoint) => waypoint.latLng);
    this.receivedStops = stops;
    const fails = this.fails;
    const distance = this.distance;
    const answer = () => {
      if (fails) {
        callback.call(context, { status: -1, message: 'No route found' });
        return;
      }
      callback.call(context, undefined, [
        {
          name: 'Walk',
          coordinates: stops,
          waypoints: stops,
          inputWaypoints: waypoints,
          waypointIndices: stops.map((_, index) => index),
          instructions: [],
          summary: { totalDistance: distance, totalTime: 2400 },
        },
      ]);
    };
    if (this.holding) {
      this.held.push(answer);
      return;
    }
    // Like a real server, the answer comes back later, not while the map is still adding the path.
    await Promise.resolve();
    answer();
  }
}

describe('MapView', () => {
  let fixture: ComponentFixture<MapView>;
  let router: FakeRouter;
  let lengths: (number | null)[];

  async function show(locations: MapLocation[], showPath: boolean): Promise<void> {
    fixture.componentRef.setInput('locations', locations);
    fixture.componentRef.setInput('showPath', showPath);
    await fixture.whenStable();
  }

  function count(selector: string): number {
    return fixture.nativeElement.querySelectorAll(selector).length;
  }

  beforeEach(() => {
    router = new FakeRouter();
    vi.spyOn(L.Routing, 'osrmv1').mockReturnValue(router as unknown as L.Routing.OSRMv1);

    fixture = TestBed.createComponent(MapView);
    lengths = [];
    fixture.componentInstance.pathLength.subscribe((length) => lengths.push(length));
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows exactly one pin for each location (P1)', async () => {
    await show([FORTRESS, SQUARE, PARK], false);

    expect(count('.leaflet-marker-icon')).toBe(3);
  });

  it('draws no path while showPath is off (P2)', async () => {
    await show([FORTRESS, SQUARE, PARK], false);

    expect(router.calls).toBe(0);
    expect(count('.leaflet-overlay-pane path')).toBe(0);
    expect(lengths.at(-1)).toBeNull();
  });

  it('asks for a walking path through the locations in order and reports its length (P3, P4)', async () => {
    await show([FORTRESS, SQUARE, PARK, BEACH], true);

    const stops = router.receivedStops.map((stop) => [stop.lat, stop.lng]);
    expect(stops).toEqual([
      [FORTRESS.latitude, FORTRESS.longitude],
      [SQUARE.latitude, SQUARE.longitude],
      [PARK.latitude, PARK.longitude],
      [BEACH.latitude, BEACH.longitude],
    ]);
    expect(count('.leaflet-overlay-pane path')).toBeGreaterThan(0);
    expect(lengths.at(-1)).toBe(3.2);
  });

  it('shows a message and reports no length when a new path cannot be created (P5)', async () => {
    await show([FORTRESS, SQUARE], true);
    expect(lengths.at(-1)).toBe(3.2);

    router.fails = true;
    await show([PARK, BEACH], true);

    expect(fixture.nativeElement.textContent).toContain('Path could not be created');
    expect(lengths.at(-1)).toBeNull();
  });

  it('shows that the path is loading while the server has not answered (P8)', async () => {
    router.holding = true;
    await show([FORTRESS, SQUARE], true);

    expect(fixture.nativeElement.textContent).toContain('Loading path...');
    expect(lengths.at(-1)).toBeNull();
  });

  it('draws no path with fewer than two locations (P6)', async () => {
    await show([FORTRESS], true);

    expect(router.calls).toBe(0);
    expect(count('.leaflet-overlay-pane path')).toBe(0);
    expect(lengths.at(-1)).toBeNull();
  });
  it('does not ask for a new path when the same stops arrive in a new array', async () => {
    await show([FORTRESS, SQUARE], true);

    await show([{ ...FORTRESS }, { ...SQUARE }], true);

    expect(router.calls).toBe(1);
    expect(lengths.at(-1)).toBe(3.2);
  });

  it('ignores the answer for an old path that arrives after the stops changed', async () => {
    router.holding = true;
    await show([FORTRESS, SQUARE], true);

    router.holding = false;
    router.distance = 5000;
    await show([PARK, BEACH], true);
    router.held.forEach((answer) => answer());
    await fixture.whenStable();

    expect(lengths.at(-1)).toBe(5);
  });

  it('can leave the page while the path is loading', async () => {
    router.holding = true;
    await show([FORTRESS, SQUARE], true);
    const before = lengths.length;

    expect(() => fixture.destroy()).not.toThrow();
    expect(() => router.held.forEach((answer) => answer())).not.toThrow();
    expect(lengths.length).toBe(before);
  });

  it('writes the label on the pin of a location that has one and keeps the plain pin for the rest', async () => {
    await show([{ ...FORTRESS, label: 'S' }, SQUARE], false);

    expect(count('.leaflet-marker-icon')).toBe(2);
    expect(count('.map-label')).toBe(1);
    expect(fixture.nativeElement.querySelector('.map-label').textContent).toBe('S');
  });

  it('still shows the name of a labeled pin when the mouse is over it', async () => {
    let leafletMap!: L.Map;
    const createMap = L.map;
    vi.spyOn(L, 'map').mockImplementation((element, options) => {
      leafletMap = createMap(element, options);
      return leafletMap;
    });
    await show([{ ...FORTRESS, label: 'S' }], false);

    leafletMap.eachLayer((layer) => {
      if (layer instanceof L.Marker) {
        layer.fire('mouseover');
      }
    });

    expect(fixture.nativeElement.querySelector('.leaflet-tooltip')?.textContent).toBe(FORTRESS.name);
  });

  it('shows a label as plain text, never as HTML', async () => {
    await show([{ ...FORTRESS, label: '<b>1</b>' }], false);

    const label = fixture.nativeElement.querySelector('.map-label');
    expect(label.querySelector('b')).toBeNull();
    expect(label.textContent).toBe('<b>1</b>');
  });

  describe('pins with a tone', () => {
    it('draws a pin without a tone as before', async () => {
      await show([FORTRESS, { ...SQUARE, label: '1' }], false);

      expect(count('img.leaflet-marker-icon')).toBe(1);
      expect(count('.map-label')).toBe(1);
      expect(count('.map-label--low, .map-label--medium, .map-label--high')).toBe(0);
    });

    it('colours the pin of a location with a tone and keeps its label', async () => {
      await show([{ ...FORTRESS, label: '1', tone: 'high' }, { ...SQUARE, label: '2', tone: 'low' }], false);

      expect(count('.map-label--high')).toBe(1);
      expect(count('.map-label--low')).toBe(1);
      expect(fixture.nativeElement.querySelector('.map-label--high').textContent).toBe('1');
    });
  });

  describe('clicking a pin', () => {
    const MARKED_PARK: MapLocation = { ...PARK, id: 'park', label: '2' };
    let clicks: MapLocation[];
    let picks: MapLocation[];

    beforeEach(() => {
      clicks = [];
      picks = [];
      fixture.componentInstance.locationClicked.subscribe((location) => clicks.push(location));
      fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
    });

    // A real click in the page, so it goes through Leaflet the way the user's click does.
    function clickPin(): void {
      fixture.nativeElement
        .querySelector('.leaflet-marker-icon')
        .dispatchEvent(new MouseEvent('click', { bubbles: true }));
    }

    it('reports the clicked location as the page passed it, id included', async () => {
      await show([MARKED_PARK], false);

      clickPin();

      expect(clicks).toEqual([MARKED_PARK]);
      expect(clicks[0]).toBe(MARKED_PARK);
    });

    it('does not pick a new location when a pin is clicked while pickLocation is on', async () => {
      fixture.componentRef.setInput('pickLocation', true);
      await show([MARKED_PARK], false);

      clickPin();

      expect(clicks).toEqual([MARKED_PARK]);
      expect(picks).toEqual([]);
    });
  });

  describe('showing a circle', () => {
    const SEARCH_AREA: MapCircle = { latitude: BEACH.latitude, longitude: BEACH.longitude, radiusMeters: 800 };
    let leafletMap: L.Map;

    // Keeps the Leaflet map the component creates, so a test can look at what is drawn on it.
    beforeEach(() => {
      const createMap = L.map;
      vi.spyOn(L, 'map').mockImplementation((element, options) => {
        leafletMap = createMap(element, options);
        return leafletMap;
      });
    });

    async function showCircle(circle: MapCircle | null): Promise<void> {
      fixture.componentRef.setInput('circle', circle);
      await fixture.whenStable();
    }

    function circles(): L.Circle[] {
      const found: L.Circle[] = [];
      leafletMap.eachLayer((layer) => {
        if (layer instanceof L.Circle) {
          found.push(layer);
        }
      });
      return found;
    }

    it('draws no circle when the page passes none, so the map looks as before', async () => {
      await show([FORTRESS, SQUARE], false);

      expect(count('.map-circle')).toBe(0);
      expect(circles()).toEqual([]);
    });

    it('draws one circle with the given centre and radius in metres', async () => {
      await show([FORTRESS, SQUARE], false);
      await showCircle(SEARCH_AREA);

      expect(count('.map-circle')).toBe(1);
      const [circle] = circles();
      expect([circle.getLatLng().lat, circle.getLatLng().lng]).toEqual([SEARCH_AREA.latitude, SEARCH_AREA.longitude]);
      expect(circle.getRadius()).toBe(SEARCH_AREA.radiusMeters);
    });

    it('removes the circle when the page passes null', async () => {
      await showCircle(SEARCH_AREA);

      await showCircle(null);

      expect(count('.map-circle')).toBe(0);
      expect(circles()).toEqual([]);
    });

    it('fits the view around every pin and the whole circle together', async () => {
      const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
      await show([FORTRESS, SQUARE], false);
      await showCircle(SEARCH_AREA);

      const view = fitBounds.mock.lastCall![0] as L.LatLngBounds;
      const circleBounds = L.latLng(SEARCH_AREA.latitude, SEARCH_AREA.longitude).toBounds(
        SEARCH_AREA.radiusMeters * 2,
      );
      expect(view.contains([FORTRESS.latitude, FORTRESS.longitude])).toBe(true);
      expect(view.contains([SQUARE.latitude, SQUARE.longitude])).toBe(true);
      expect(view.contains(circleBounds)).toBe(true);
    });

    it('fits the view around the circle when there are no pins', async () => {
      const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
      await show([], false);
      await showCircle(SEARCH_AREA);

      const view = fitBounds.mock.lastCall![0] as L.LatLngBounds;
      const circleBounds = L.latLng(SEARCH_AREA.latitude, SEARCH_AREA.longitude).toBounds(
        SEARCH_AREA.radiusMeters * 2,
      );
      expect(view.contains(circleBounds)).toBe(true);
    });

    it('still reports a click inside the circle while pickLocation is on', async () => {
      const picks: MapLocation[] = [];
      fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
      fixture.componentRef.setInput('pickLocation', true);
      await showCircle(SEARCH_AREA);

      leafletMap.fire('click', { latlng: L.latLng(BEACH.latitude, BEACH.longitude) });

      // Leaflet's arithmetic can change the last decimal places, far below a metre.
      expect(picks.length).toBe(1);
      expect(picks[0].latitude).toBeCloseTo(BEACH.latitude, 6);
      expect(picks[0].longitude).toBeCloseTo(BEACH.longitude, 6);
    });
  });

  describe('keeping the view', () => {
    const SEARCH_AREA: MapCircle = { latitude: BEACH.latitude, longitude: BEACH.longitude, radiusMeters: 800 };
    let leafletMap: L.Map;

    // Keeps the Leaflet map the component creates, so a test can look at its view and move it.
    beforeEach(() => {
      const createMap = L.map;
      vi.spyOn(L, 'map').mockImplementation((element, options) => {
        leafletMap = createMap(element, options);
        return leafletMap;
      });
    });

    // Far from Novi Sad, so a jump back there cannot go unnoticed.
    function moveToBelgrade(): void {
      leafletMap.setView([44.8125, 20.4612], 15, { animate: false });
    }

    function expectBelgrade(): void {
      expect(leafletMap.getCenter().lat).toBeCloseTo(44.8125, 3);
      expect(leafletMap.getCenter().lng).toBeCloseTo(20.4612, 3);
      expect(leafletMap.getZoom()).toBe(15);
    }

    it('starts an empty map at Novi Sad', async () => {
      await show([], false);

      expect(leafletMap.getCenter().lat).toBeCloseTo(45.2551, 3);
      expect(leafletMap.getCenter().lng).toBeCloseTo(19.8451, 3);
      expect(leafletMap.getZoom()).toBe(13);
    });

    it('stays where it is when the circle is removed', async () => {
      fixture.componentRef.setInput('circle', SEARCH_AREA);
      await fixture.whenStable();
      moveToBelgrade();

      fixture.componentRef.setInput('circle', null);
      await fixture.whenStable();

      expect(count('.map-circle')).toBe(0);
      expectBelgrade();
    });

    it('stays where it is when the pins are removed', async () => {
      await show([FORTRESS, SQUARE], false);
      moveToBelgrade();

      await show([], false);

      expect(count('.leaflet-marker-icon')).toBe(0);
      expectBelgrade();
    });
  });

  describe('showing zones', () => {
    // Two neighbouring squares of about 200 m in Novi Sad.
    const WEST_ZONE: MapZone = { id: 'west', south: 45.25, west: 19.84, north: 45.252, east: 19.843, label: '12', name: '12 searches' };
    const EAST_ZONE: MapZone = { id: 'east', south: 45.25, west: 19.843, north: 45.252, east: 19.846, label: '3', tone: 'low' };
    let leafletMap: L.Map;
    let zoneClicks: MapZone[];

    // Keeps the Leaflet map the component creates, so a test can look at it and zoom it.
    beforeEach(() => {
      const createMap = L.map;
      vi.spyOn(L, 'map').mockImplementation((element, options) => {
        leafletMap = createMap(element, options);
        return leafletMap;
      });
      zoneClicks = [];
      fixture.componentInstance.zoneClicked.subscribe((zone) => zoneClicks.push(zone));
    });

    async function showZones(zones: MapZone[]): Promise<void> {
      fixture.componentRef.setInput('zones', zones);
      await fixture.whenStable();
    }

    // A real click in the page, so it goes through Leaflet the way the user's click does.
    function clickZone(index: number): void {
      const zones = fixture.nativeElement.querySelectorAll('path.map-zone');
      zones[index].dispatchEvent(new MouseEvent('click', { bubbles: true }));
    }

    function zoomTo(zoom: number): void {
      leafletMap.setView([45.251, 19.843], zoom, { animate: false });
    }

    function labels(): string[] {
      return Array.from(fixture.nativeElement.querySelectorAll('.map-zone-label') as NodeListOf<HTMLElement>).map(
        (label) => label.textContent ?? '',
      );
    }

    it('draws no zone when the page passes none, so the map looks as before', async () => {
      await show([FORTRESS, SQUARE], false);

      expect(count('.map-zone')).toBe(0);
      expect(count('.map-zone-label')).toBe(0);
    });

    it('draws one square for each zone with its label written in it', async () => {
      await showZones([WEST_ZONE, EAST_ZONE]);
      zoomTo(16);

      expect(count('path.map-zone')).toBe(2);
      expect(labels().sort()).toEqual(['12', '3']);
    });

    it('shows a zone label as plain text, never as HTML', async () => {
      await showZones([{ ...WEST_ZONE, label: '<b>1</b>' }]);
      zoomTo(16);

      const label = fixture.nativeElement.querySelector('.map-zone-label');
      expect(label.querySelector('b')).toBeNull();
      expect(label.textContent).toBe('<b>1</b>');
    });

    it('reports the clicked zone as the page passed it, id included', async () => {
      await showZones([WEST_ZONE]);

      clickZone(0);

      expect(zoneClicks).toEqual([WEST_ZONE]);
      expect(zoneClicks[0]).toBe(WEST_ZONE);
    });

    it('does not pick a new location when a zone is clicked, but still picks one beside it', async () => {
      const picks: MapLocation[] = [];
      fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
      fixture.componentRef.setInput('pickLocation', true);
      await showZones([WEST_ZONE]);

      clickZone(0);
      expect(picks).toEqual([]);

      leafletMap.fire('click', { latlng: L.latLng(BEACH.latitude, BEACH.longitude) });
      expect(picks.length).toBe(1);
      expect(zoneClicks).toEqual([WEST_ZONE]);
    });

    it('keeps a pin inside a zone clickable, without clicking the zone', async () => {
      const pinClicks: MapLocation[] = [];
      fixture.componentInstance.locationClicked.subscribe((location) => pinClicks.push(location));
      const pin: MapLocation = { id: 'inside', latitude: 45.251, longitude: 19.8415, label: '1' };
      await show([pin], false);
      await showZones([WEST_ZONE]);

      fixture.nativeElement
        .querySelector('.leaflet-marker-pane .leaflet-marker-icon')
        .dispatchEvent(new MouseEvent('click', { bubbles: true }));

      expect(pinClicks).toEqual([pin]);
      expect(zoneClicks).toEqual([]);
    });

    it('fits the view around every pin and every zone together', async () => {
      const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
      await show([FORTRESS], false);
      await showZones([WEST_ZONE, EAST_ZONE]);

      const view = fitBounds.mock.lastCall![0] as L.LatLngBounds;
      expect(view.contains([FORTRESS.latitude, FORTRESS.longitude])).toBe(true);
      expect(view.contains(L.latLngBounds([WEST_ZONE.south, WEST_ZONE.west], [WEST_ZONE.north, WEST_ZONE.east]))).toBe(true);
      expect(view.contains(L.latLngBounds([EAST_ZONE.south, EAST_ZONE.west], [EAST_ZONE.north, EAST_ZONE.east]))).toBe(true);
    });

    describe('when zones take no click', () => {
      let picks: MapLocation[];

      beforeEach(() => {
        picks = [];
        fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
        fixture.componentRef.setInput('pickLocation', true);
      });

      it('lets a click inside a zone pick a location and does not report the zone', async () => {
        fixture.componentRef.setInput('zonesClickable', false);
        await showZones([WEST_ZONE]);
        zoomTo(16);

        clickZone(0);

        expect(picks.length).toBe(1);
        expect(zoneClicks).toEqual([]);
        expect(count('path.map-zone')).toBe(1);
        expect(labels()).toEqual(['12']);
      });

      it('keeps a pin inside a zone clickable', async () => {
        const pinClicks: MapLocation[] = [];
        fixture.componentInstance.locationClicked.subscribe((location) => pinClicks.push(location));
        const pin: MapLocation = { id: 'inside', latitude: 45.251, longitude: 19.8415, label: '1' };
        fixture.componentRef.setInput('zonesClickable', false);
        await show([pin], false);
        await showZones([WEST_ZONE]);

        fixture.nativeElement
          .querySelector('.leaflet-marker-pane .leaflet-marker-icon')
          .dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(pinClicks).toEqual([pin]);
        expect(picks).toEqual([]);
      });

      it('applies a change at once while the map is open, without moving the view', async () => {
        await showZones([WEST_ZONE]);
        zoomTo(16);
        const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
        const before = leafletMap.getCenter();

        fixture.componentRef.setInput('zonesClickable', false);
        await fixture.whenStable();
        clickZone(0);
        expect(picks.length).toBe(1);
        expect(zoneClicks).toEqual([]);

        fixture.componentRef.setInput('zonesClickable', true);
        await fixture.whenStable();
        clickZone(0);
        expect(picks.length).toBe(1);
        expect(zoneClicks).toEqual([WEST_ZONE]);

        expect(fitBounds).not.toHaveBeenCalled();
        expect(leafletMap.getCenter().equals(before)).toBe(true);
        expect(leafletMap.getZoom()).toBe(16);
      });
    });

    it('hides the labels when the squares get smaller than them on zooming out, and shows them again on zooming in', async () => {
      await showZones([WEST_ZONE, EAST_ZONE]);

      zoomTo(16);
      expect(labels().length).toBe(2);

      zoomTo(12);
      expect(labels()).toEqual([]);
      expect(count('path.map-zone')).toBe(2);

      zoomTo(16);
      expect(labels().length).toBe(2);
    });
  });

  describe('showing the walked track', () => {
    // Walked from the square towards the beach, past where the planned stops are.
    const TRACK: MapPoint[] = [
      { latitude: 45.2551, longitude: 19.8451 },
      { latitude: 45.2502, longitude: 19.8405 },
      { latitude: 45.2431, longitude: 19.8398 },
    ];
    let leafletMap: L.Map;

    // Keeps the Leaflet map the component creates, so a test can look at what is drawn on it.
    beforeEach(() => {
      const createMap = L.map;
      vi.spyOn(L, 'map').mockImplementation((element, options) => {
        leafletMap = createMap(element, options);
        return leafletMap;
      });
    });

    async function showTrack(track: MapPoint[]): Promise<void> {
      fixture.componentRef.setInput('track', track);
      await fixture.whenStable();
    }

    function tracks(): L.Polyline[] {
      const found: L.Polyline[] = [];
      leafletMap.eachLayer((layer) => {
        if (layer instanceof L.Polyline && layer.options.className === 'map-track') {
          found.push(layer);
        }
      });
      return found;
    }

    function trackPoints(line: L.Polyline): number[][] {
      return (line.getLatLngs() as L.LatLng[]).map((point) => [point.lat, point.lng]);
    }

    it('draws no track when the page passes none, so the map looks as before', async () => {
      await show([FORTRESS, SQUARE], false);

      expect(count('.map-track')).toBe(0);
      expect(tracks()).toEqual([]);
    });

    it('draws no line for a single point', async () => {
      await showTrack([TRACK[0]]);

      expect(count('.map-track')).toBe(0);
    });

    it('draws one straight line through the points in their order, without asking the server', async () => {
      await showTrack(TRACK);

      expect(count('.map-track')).toBe(1);
      const [line] = tracks();
      expect(trackPoints(line)).toEqual(TRACK.map((point) => [point.latitude, point.longitude]));
      expect(router.calls).toBe(0);
    });

    it('looks different from the planned path, not only in colour', async () => {
      await showTrack(TRACK);

      const [line] = tracks();
      expect(line.options.dashArray).toBeTruthy();
    });

    it('asks for the planned path through the locations only and keeps its length', async () => {
      await show([FORTRESS, SQUARE], true);
      await showTrack(TRACK);

      expect(router.calls).toBe(1);
      expect(router.receivedStops.length).toBe(2);
      expect(lengths.at(-1)).toBe(3.2);
      expect(count('.map-track')).toBe(1);
    });

    it('still shows the track when the planned path cannot be created', async () => {
      router.fails = true;
      await showTrack(TRACK);
      await show([FORTRESS, SQUARE], true);

      expect(fixture.nativeElement.textContent).toContain('Path could not be created');
      expect(count('.map-track')).toBe(1);
    });

    it('fits the view around every pin and the whole track together', async () => {
      const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
      await show([FORTRESS], false);
      await showTrack(TRACK);

      const view = fitBounds.mock.lastCall![0] as L.LatLngBounds;
      expect(view.contains([FORTRESS.latitude, FORTRESS.longitude])).toBe(true);
      TRACK.forEach((point) => expect(view.contains([point.latitude, point.longitude])).toBe(true));
    });

    it('lets a click on the line through to the map while pickLocation is on', async () => {
      const picks: MapLocation[] = [];
      fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
      fixture.componentRef.setInput('pickLocation', true);
      await showTrack(TRACK);

      fixture.nativeElement.querySelector('path.map-track').dispatchEvent(new MouseEvent('click', { bubbles: true }));

      expect(picks.length).toBe(1);
    });
  });

  describe('picking a location', () => {
    let leafletMap: L.Map;
    let picks: MapLocation[];

    // Keeps the Leaflet map the component creates, so a test can click on it.
    beforeEach(() => {
      const createMap = L.map;
      vi.spyOn(L, 'map').mockImplementation((element, options) => {
        leafletMap = createMap(element, options);
        return leafletMap;
      });
      picks = [];
      fixture.componentInstance.locationPicked.subscribe((location) => picks.push(location));
    });

    async function pick(pickLocation: boolean, selectedLocation: MapLocation | null): Promise<void> {
      fixture.componentRef.setInput('pickLocation', pickLocation);
      fixture.componentRef.setInput('selectedLocation', selectedLocation);
      await fixture.whenStable();
    }

    function clickAt(location: MapLocation): void {
      leafletMap.fire('click', { latlng: L.latLng(location.latitude, location.longitude) });
    }

    function pickedPinPlace(): number[] {
      const places: number[][] = [];
      leafletMap.eachLayer((layer) => {
        if (layer instanceof L.CircleMarker) {
          places.push([layer.getLatLng().lat, layer.getLatLng().lng]);
        }
      });
      expect(places.length).toBe(1);
      return places[0];
    }

    it('does not report a click while pickLocation is off (P1)', async () => {
      await pick(false, null);

      clickAt(PARK);

      expect(picks).toEqual([]);
    });

    it('reports the latitude and longitude of the clicked place (P4)', async () => {
      await pick(true, null);

      clickAt(PARK);

      expect(picks).toEqual([{ latitude: PARK.latitude, longitude: PARK.longitude }]);
    });

    it('shows one picked pin at the given location next to the ordinary pins and moves it when the location changes (P2, P3, P5)', async () => {
      await show([FORTRESS, PARK], false);
      await pick(true, SQUARE);

      expect(count('.picked-pin')).toBe(1);
      expect(count('.leaflet-marker-icon')).toBe(2);
      expect(pickedPinPlace()).toEqual([SQUARE.latitude, SQUARE.longitude]);

      await pick(true, BEACH);

      expect(count('.picked-pin')).toBe(1);
      expect(count('.leaflet-marker-icon')).toBe(2);
      expect(pickedPinPlace()).toEqual([BEACH.latitude, BEACH.longitude]);
    });

    it('does not move the picked pin on a click until the page passes the new location', async () => {
      await pick(true, SQUARE);

      clickAt(BEACH);
      await fixture.whenStable();

      expect(count('.picked-pin')).toBe(1);
      expect(pickedPinPlace()).toEqual([SQUARE.latitude, SQUARE.longitude]);
    });

    it('shows the name of the picked location on its pin', async () => {
      await pick(true, { ...SQUARE, name: 'You are here' });

      const tooltip = fixture.nativeElement.querySelector('.leaflet-tooltip');
      expect(tooltip?.textContent).toBe('You are here');
    });
  });
});
