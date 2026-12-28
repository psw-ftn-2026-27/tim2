import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { PriceAlertDto } from '../../api/payment-api-types';
import { PriceAlertManagement } from '../price-alert-management';

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-price-alerts',
  styleUrl: './price-alerts.scss',
  templateUrl: './price-alerts.html',
})
export class PriceAlerts {
  protected readonly auth = inject(Auth);
  private readonly priceAlertManagement = inject(PriceAlertManagement);

  // The server returns the alert closest to its target first.
  protected readonly alerts = httpResource<PriceAlertDto[]>(() => '/api/payment/price-alerts');

  protected readonly editing = signal<PriceAlertDto | null>(null);
  private readonly editedCurrentPrice = computed(() => this.editing()?.currentPrice ?? 0);

  // The same rules the server enforces, so the user sees them before pressing Save.
  protected readonly form = form(signal({ targetPrice: 1 }), (path) => {
    required(path.targetPrice, { message: 'A price is required.' });
    min(path.targetPrice, 1, { message: 'The price must be at least 1 EC.' });
    validate(path.targetPrice, ({ value }) =>
      value() < this.editedCurrentPrice()
        ? undefined
        : { kind: 'notBelowCurrent', message: 'The price must be below the current price.' },
    );
  });

  protected readonly confirmingId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected startEdit(alert: PriceAlertDto): void {
    this.error.set(null);
    this.confirmingId.set(null);
    this.form().reset({ targetPrice: alert.targetPrice });
    this.editing.set(alert);
  }

  protected cancelEdit(): void {
    this.editing.set(null);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    const editing = this.editing();
    if (editing === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.priceAlertManagement.update(editing.id, {
        targetPrice: this.form.targetPrice().value(),
      });
      this.editing.set(null);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not change the price alert.'));
    } finally {
      this.alerts.reload();
      this.pending.set(false);
    }
  }

  protected askToConfirm(id: string): void {
    this.error.set(null);
    this.editing.set(null);
    this.confirmingId.set(id);
  }

  protected cancelConfirm(): void {
    this.confirmingId.set(null);
  }

  protected async delete(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.priceAlertManagement.delete(id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the price alert.'));
    } finally {
      this.alerts.reload();
      this.confirmingId.set(null);
      this.pending.set(false);
    }
  }
}
