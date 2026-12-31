import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PreferredRegionDto,
  RegionOfferDto,
  TourInRegionDto,
} from '../../api/exploration-api-types';
import { PreferredRegionManagement } from '../preferred-region-management';
import { EMPTY_REGION, regionCircle, regionFormSchema, toRegionData } from '../region-form-schema';
import { RegionOffer } from '../region-offer/region-offer';

const pageSize = 10;

@Component({
  imports: [FormField, LoginRequired, MapView, RegionOffer, RouterLink],
  selector: 'app-my-regions',
  styleUrl: './my-regions.scss',
  templateUrl: './my-regions.html',
})
export class MyRegions {
  protected readonly auth = inject(Auth);

  private readonly regionManagement = inject(PreferredRegionManagement);

  protected readonly regions = httpResource<PreferredRegionDto[]>(
    () => '/api/exploration/preferred-regions/mine',
  );

  // The region chosen with "Show"; null until the first click.
  private readonly shownRegionId = signal<string | null>(null);

  protected readonly shownRegion = computed<PreferredRegionDto | null>(() => {
    const regions = this.regions.hasValue() ? this.regions.value() : [];
    return regions.find((region) => region.id === this.shownRegionId()) ?? null;
  });

  protected readonly page = signal(1);

  protected readonly tours = httpResource<PageResult<TourInRegionDto>>(() => {
    const regionId = this.shownRegionId();
    if (regionId === null) {
      return undefined;
    }
    return `/api/exploration/preferred-regions/${regionId}/tours?page=${this.page()}&pageSize=${pageSize}`;
  });

  // Covers all tours of the shown region, so it does not depend on the page of the tour list.
  protected readonly offer = httpResource<RegionOfferDto>(() => {
    const regionId = this.shownRegionId();
    return regionId === null ? undefined : `/api/exploration/preferred-regions/${regionId}/offer`;
  });

  // The offer then shows the only message about the empty region, so the tour list is left out.
  protected readonly isRegionEmpty = computed(
    () => !this.offer.isLoading() && this.offer.hasValue() && this.offer.value().tourCount === 0,
  );

  // The centre of every region, labelled with its row number, and the tours of the shown region.
  protected readonly locations = computed<MapLocation[]>(() => {
    const regions = this.regions.hasValue() ? this.regions.value() : [];
    const locations: MapLocation[] = regions.map((region, index) => ({
      latitude: region.latitude,
      longitude: region.longitude,
      name: region.name,
      label: String(index + 1),
    }));

    const tours =
      this.shownRegion() !== null && this.tours.hasValue() ? this.tours.value().items : [];
    for (const tour of tours) {
      // A tour with a hidden start comes without coordinates, so it has no pin.
      if (tour.firstKeyPointLatitude !== null && tour.firstKeyPointLongitude !== null) {
        locations.push({
          latitude: tour.firstKeyPointLatitude,
          longitude: tour.firstKeyPointLongitude,
          name: tour.name,
        });
      }
    }
    return locations;
  });

  protected readonly shownCircle = computed(() => {
    const region = this.shownRegion();
    return region === null
      ? null
      : regionCircle(region.latitude, region.longitude, region.radiusKm);
  });

  protected readonly isFirstPage = computed(() => this.page() === 1);

  protected readonly isLastPage = computed(
    () => this.page() * pageSize >= (this.tours.hasValue() ? this.tours.value().totalCount : 0),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The edit form is open while this is set.
  protected readonly editingRegionId = signal<string | null>(null);
  protected readonly saveError = signal<string | null>(null);

  private readonly model = signal({ ...EMPTY_REGION });

  protected readonly form = form(this.model, regionFormSchema);

  protected readonly selectedCentre = computed<MapLocation | null>(() => {
    const { latitude, longitude } = this.model();
    return latitude !== null && longitude !== null ? { latitude, longitude } : null;
  });

  // Reads only the fields it needs, so typing the name does not make the map fit its view again.
  protected readonly editedCircle = computed(() =>
    regionCircle(
      this.form.latitude().value(),
      this.form.longitude().value(),
      this.form.radiusKm().value(),
    ),
  );

  protected show(regionId: string): void {
    this.shownRegionId.set(regionId);
    this.page.set(1);
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }

  protected edit(region: PreferredRegionDto): void {
    this.error.set(null);
    this.saveError.set(null);
    this.form().reset({
      name: region.name,
      latitude: region.latitude,
      longitude: region.longitude,
      radiusKm: region.radiusKm,
    });
    this.editingRegionId.set(region.id);
  }

  protected cancelEdit(): void {
    this.saveError.set(null);
    this.editingRegionId.set(null);
  }

  protected pickCentre(location: MapLocation): void {
    this.form.latitude().value.set(location.latitude);
    this.form.longitude().value.set(location.longitude);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    const regionId = this.editingRegionId();
    const region = toRegionData(this.model());
    if (regionId === null || region === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    this.saveError.set(null);
    try {
      await this.regionManagement.change(regionId, region);
      this.editingRegionId.set(null);
      this.regions.reload();
      // The changed region can hold other tours, and fewer pages of them.
      if (this.shownRegionId() === regionId) {
        this.page.set(1);
        this.tours.reload();
        this.offer.reload();
      }
    } catch (failure) {
      this.saveError.set(serverMessage(failure, 'Could not save the region.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(regionId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.regionManagement.delete(regionId);
      if (this.shownRegionId() === regionId) {
        this.shownRegionId.set(null);
      }
      if (this.editingRegionId() === regionId) {
        this.cancelEdit();
      }
      this.regions.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the region.'));
    } finally {
      this.pending.set(false);
    }
  }
}
