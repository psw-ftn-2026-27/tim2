import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { PreferredRegionManagement } from '../preferred-region-management';
import { EMPTY_REGION, regionCircle, regionFormSchema, toRegionData } from '../region-form-schema';

@Component({
  imports: [FormField, LoginRequired, MapView, RouterLink],
  selector: 'app-create-region',
  styleUrl: './create-region.scss',
  templateUrl: './create-region.html',
})
export class CreateRegion {
  protected readonly auth = inject(Auth);

  private readonly regionManagement = inject(PreferredRegionManagement);
  private readonly router = inject(Router);

  private readonly model = signal({ ...EMPTY_REGION });

  protected readonly form = form(this.model, regionFormSchema);

  protected readonly selectedCentre = computed<MapLocation | null>(() => {
    const { latitude, longitude } = this.model();
    return latitude !== null && longitude !== null ? { latitude, longitude } : null;
  });

  // Reads only the fields it needs, so typing the name does not make the map fit its view again.
  protected readonly circle = computed(() =>
    regionCircle(
      this.form.latitude().value(),
      this.form.longitude().value(),
      this.form.radiusKm().value(),
    ),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected pickCentre(location: MapLocation): void {
    this.form.latitude().value.set(location.latitude);
    this.form.longitude().value.set(location.longitude);
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    const region = toRegionData(this.model());
    if (region === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.regionManagement.add(region);
      await this.router.navigate(['/exploration/regions/mine']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the region.'));
    } finally {
      this.pending.set(false);
    }
  }
}
