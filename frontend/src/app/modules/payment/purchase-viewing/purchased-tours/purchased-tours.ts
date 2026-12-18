import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PurchasedTourDto } from '../../api/payment-api-types';
import { PurchaseViewing } from '../purchase-viewing';

const pageSize = 20;

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-purchased-tours',
  styleUrl: './purchased-tours.scss',
  templateUrl: './purchased-tours.html',
})
export class PurchasedTours {
  protected readonly auth = inject(Auth);
  private readonly purchaseViewing = inject(PurchaseViewing);

  protected readonly page = signal(1);

  protected readonly tours = httpResource<PageResult<PurchasedTourDto>>(
    () => `/api/payment/purchases/tours?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.tours.value()?.totalCount ?? 0),
  );

  // The tour whose row shows the refund confirmation instead of the Refund button.
  protected readonly confirmingTourId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly refunded = signal(false);
  protected readonly refundError = signal<{ tourId: string; message: string } | null>(null);

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  // Only shows why a purchase can or cannot be refunded; the server decides when Confirm is clicked.
  protected refundState(tour: PurchasedTourDto): 'refunded' | 'reduced' | 'started' | 'expired' | 'refundable' {
    if (tour.refundedAt !== null) {
      return 'refunded';
    }
    if (tour.isReducedPrice) {
      return 'reduced';
    }
    if (tour.isStarted) {
      return 'started';
    }
    if (new Date(tour.refundDeadline) < new Date()) {
      return 'expired';
    }
    return 'refundable';
  }

  protected askToRefund(tourId: string): void {
    this.confirmingTourId.set(tourId);
    this.refundError.set(null);
  }

  protected cancelRefund(): void {
    this.confirmingTourId.set(null);
  }

  protected async refund(tourId: string): Promise<void> {
    this.pending.set(true);
    this.refunded.set(false);
    this.refundError.set(null);
    try {
      await this.purchaseViewing.refund(tourId);
      this.refunded.set(true);
      this.confirmingTourId.set(null);
      this.tours.reload();
    } catch (failure) {
      this.refundError.set({ tourId, message: serverMessage(failure, 'Could not refund the tour.') });
    } finally {
      this.pending.set(false);
    }
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
