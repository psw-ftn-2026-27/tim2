import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { CouponProductDto, DiscountDto } from '../../api/payment-api-types';
import { DiscountManagement } from '../discount-management';

// One checkbox per published tour of the owner; the checked ones go into the discount.
interface DiscountProductChoice {
  id: string;
  name: string;
  selected: boolean;
}

interface DiscountFormModel {
  products: DiscountProductChoice[];
  percent: number;
  startsOn: string;
  endsOn: string;
}

const DEFAULT_PERCENT = 10;

// A discount may start today, so the date pickers start from today (yyyy-MM-dd).
function today(): string {
  const date = new Date();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-discounts',
  styleUrl: './discounts.scss',
  templateUrl: './discounts.html',
})
export class Discounts {
  private readonly discountManagement = inject(DiscountManagement);

  protected readonly discounts = httpResource<DiscountDto[]>(() => '/api/payment/discounts');
  // The owner's published tours are the same list the coupons page offers.
  protected readonly products = httpResource<CouponProductDto[]>(
    () => '/api/payment/coupons/products',
  );

  private readonly model = signal<DiscountFormModel>({
    products: [],
    percent: DEFAULT_PERCENT,
    startsOn: '',
    endsOn: '',
  });

  protected readonly form = form(this.model, (path) => {
    required(path.percent, { message: 'Percent is required.' });
    min(path.percent, 1, { message: 'Percent must be at least 1.' });
    max(path.percent, 99, { message: 'Percent can be at most 99.' });
    required(path.startsOn, { message: 'Start date is required.' });
    required(path.endsOn, { message: 'End date is required.' });
  });

  protected readonly hasSelectedProduct = computed(() =>
    this.model().products.some((product) => product.selected),
  );

  protected readonly minDate = today();

  // The form is open for a new discount (editingId null) or for changing an existing one.
  protected readonly formOpen = signal(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly confirming = signal<{ id: string; action: 'delete' | 'end' } | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);

  protected productNames(discount: DiscountDto): string {
    return discount.products.map((product) => product.name).join(', ');
  }

  protected formatDate(date: string): string {
    const [year, month, day] = date.split('-').map(Number);
    return new Date(year, month - 1, day).toLocaleDateString('en-GB');
  }

  protected startCreate(): void {
    this.openForm(null, [], DEFAULT_PERCENT, '', '');
  }

  protected startEdit(discount: DiscountDto): void {
    const selectedIds = discount.products.map((product) => product.id);
    this.openForm(discount.id, selectedIds, discount.percent, discount.startsOn, discount.endsOn);
  }

  protected cancelForm(): void {
    this.formOpen.set(false);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.formError.set(null);
    const { products, percent, startsOn, endsOn } = this.model();
    const dto = {
      productIds: products.filter((product) => product.selected).map((product) => product.id),
      percent,
      startsOn,
      endsOn,
    };
    try {
      const editingId = this.editingId();
      if (editingId === null) {
        await this.discountManagement.create(dto);
      } else {
        await this.discountManagement.update(editingId, dto);
      }
      this.formOpen.set(false);
      this.discounts.reload();
    } catch (failure) {
      this.formError.set(serverMessage(failure, 'Could not save the discount.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected askToConfirm(id: string, action: 'delete' | 'end'): void {
    this.error.set(null);
    this.formOpen.set(false);
    this.confirming.set({ id, action });
  }

  protected cancelConfirm(): void {
    this.confirming.set(null);
  }

  // After a rejection the list reloads, so the row shows its current status next to the message.
  protected async confirm(): Promise<void> {
    const confirming = this.confirming();
    if (confirming === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      if (confirming.action === 'delete') {
        await this.discountManagement.delete(confirming.id);
      } else {
        await this.discountManagement.endEarly(confirming.id);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, `Could not ${confirming.action} the discount.`));
    } finally {
      this.discounts.reload();
      this.confirming.set(null);
      this.pending.set(false);
    }
  }

  // The form is filled with the owner's tours at the moment it opens, so the checkboxes exist
  // as fields of the model, like every other value the user sets.
  private openForm(
    editingId: string | null,
    selectedIds: string[],
    percent: number,
    startsOn: string,
    endsOn: string,
  ): void {
    this.error.set(null);
    this.formError.set(null);
    this.confirming.set(null);
    const tours = this.products.hasValue() ? this.products.value() : [];
    const products = tours.map((tour) => ({
      id: tour.id,
      name: tour.name,
      selected: selectedIds.includes(tour.id),
    }));
    this.form().reset({ products, percent, startsOn, endsOn });
    this.editingId.set(editingId);
    this.formOpen.set(true);
  }
}
