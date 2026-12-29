import { Component, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { emptyPeakConquest, peakConquestFormSchema } from '../peak-conquest-form-schema';
import { PeakConquestManagement } from '../peak-conquest-management';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-peak-conquest',
  styleUrl: './create-peak-conquest.scss',
  templateUrl: './create-peak-conquest.html',
})
export class CreatePeakConquest {
  private readonly management = inject(PeakConquestManagement);
  private readonly router = inject(Router);

  protected readonly form = form(signal(emptyPeakConquest()), peakConquestFormSchema);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.management.create(this.form().value());
      await this.router.navigate(['/games/peak-conquests', id]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the peak conquest.'));
    } finally {
      this.pending.set(false);
    }
  }
}
