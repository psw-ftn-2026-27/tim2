import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PriceAlertDto, PriceHistoryDto } from '../../api/payment-api-types';
import { PriceAlertManagement } from '../price-alert-management';
import { PriceChart } from '../price-chart/price-chart';

const pageSize = 20;

@Component({
  imports: [FormField, LoginRequired, PriceChart, RouterLink],
  selector: 'app-price-alerts',
  styleUrl: './price-alerts.scss',
  templateUrl: './price-alerts.html',
})
export class PriceAlerts {
  protected readonly auth = inject(Auth);
  private readonly priceAlertManagement = inject(PriceAlertManagement);

  // The server returns active alerts first, the one closest to its target on top, one page at a time.
  protected readonly page = signal(1);
  protected readonly alerts = httpResource<PageResult<PriceAlertDto>>(
    () => `/api/payment/price-alerts?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.alerts.value()?.totalCount ?? 0),
  );

  // Deleting the only alert of a later page leaves that page empty; the page offers the last one
  // that still has alerts.
  protected readonly pageIsGone = computed(
    () => this.page() > 1 && (this.alerts.value()?.items.length ?? 0) === 0,
  );
  protected readonly lastPage = computed(() =>
    Math.max(1, Math.ceil((this.alerts.value()?.totalCount ?? 0) / pageSize)),
  );

  // The alert whose price history is open; no address while none is, so nothing is loaded.
  protected readonly charted = signal<PriceAlertDto | null>(null);
  protected readonly history = httpResource<PriceHistoryDto>(() => {
    const charted = this.charted();
    return charted === null ? undefined : `/api/payment/price-alerts/${charted.id}/price-history`;
  });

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

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  protected goToLastPage(): void {
    this.goToPage(this.lastPage());
  }

  protected previousPage(): void {
    this.goToPage(this.page() - 1);
  }

  protected nextPage(): void {
    this.goToPage(this.page() + 1);
  }

  // What is open belongs to an alert of the page being left.
  private goToPage(page: number): void {
    this.charted.set(null);
    this.editing.set(null);
    this.confirmingId.set(null);
    this.page.set(page);
  }

  protected toggleChart(alert: PriceAlertDto): void {
    this.charted.update((charted) => (charted?.id === alert.id ? null : alert));
  }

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
      // The line of the target price moves with the change.
      this.history.reload();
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
      if (this.charted()?.id === id) {
        this.charted.set(null);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the price alert.'));
    } finally {
      this.alerts.reload();
      this.confirmingId.set(null);
      this.pending.set(false);
    }
  }
}
