import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { CouponProductDto, CreateDiscountDto, DiscountDto } from '../../api/payment-api-types';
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

// What the form opens with: nothing for a new discount, its own values for a change.
interface DiscountFormValues {
  selectedIds: string[];
  percent: number;
  startsOn: string;
  endsOn: string;
}

type ConfirmAction = 'delete' | 'end';

const DEFAULT_PERCENT = 10;
const MAX_DURATION_DAYS = 14;
const EMPTY_DISCOUNT: DiscountFormValues = {
  selectedIds: [],
  percent: DEFAULT_PERCENT,
  startsOn: '',
  endsOn: '',
};

// Discount days are UTC calendar days on the server, so "today" is the UTC date here as well
// (yyyy-MM-dd); otherwise a discount made around local midnight would show the wrong status.
function today(): string {
  return new Date().toISOString().slice(0, 10);
}

// Days from the first to the last one, both included. yyyy-MM-dd parses as UTC midnight.
function durationDays(startsOn: string, endsOn: string): number {
  const dayInMs = 24 * 60 * 60 * 1000;
  return (Date.parse(endsOn) - Date.parse(startsOn)) / dayInMs + 1;
}

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-discounts',
  styleUrl: './discounts.scss',
  templateUrl: './discounts.html',
})
export class Discounts {
  protected readonly auth = inject(Auth);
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

  // The same rules the server enforces, so the user sees them before pressing Save.
  protected readonly form = form(this.model, (path) => {
    required(path.percent, { message: 'Percent is required.' });
    min(path.percent, 1, { message: 'Percent must be at least 1.' });
    max(path.percent, 99, { message: 'Percent can be at most 99.' });
    required(path.startsOn, { message: 'Start date is required.' });
    required(path.endsOn, { message: 'End date is required.' });
    validate(path.endsOn, ({ value, valueOf }) => {
      const startsOn = valueOf(path.startsOn);
      const endsOn = value();
      if (startsOn === '' || endsOn === '') {
        return undefined;
      }
      if (endsOn < startsOn) {
        return { kind: 'endsBeforeStart', message: 'End date must be on or after the start date.' };
      }
      if (durationDays(startsOn, endsOn) > MAX_DURATION_DAYS) {
        return { kind: 'tooLong', message: `A discount can last at most ${MAX_DURATION_DAYS} days.` };
      }
      return undefined;
    });
  });

  protected readonly hasSelectedProduct = computed(() =>
    this.model().products.some((product) => product.selected),
  );

  // Taken again whenever the form opens, so a page left open over midnight still offers today.
  protected readonly minDate = signal(today());

  // The form is open for a new discount (editingId null) or for changing an existing one.
  protected readonly formOpen = signal(false);
  protected readonly editingId = signal<string | null>(null);
  // Tours of the discount being changed that are no longer published cannot be offered, so the
  // user is told how many will drop out of the discount on save.
  protected readonly unpublishedCount = signal(0);
  protected readonly confirming = signal<{ id: string; action: ConfirmAction } | null>(null);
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
    this.openForm(null, EMPTY_DISCOUNT);
  }

  protected startEdit(discount: DiscountDto): void {
    this.openForm(discount.id, {
      selectedIds: discount.products.map((product) => product.productId),
      percent: discount.percent,
      startsOn: discount.startsOn,
      endsOn: discount.endsOn,
    });
  }

  protected cancelForm(): void {
    this.formOpen.set(false);
  }

  // The list reloads even after a rejection, so a discount that started in the meantime shows
  // its current status next to the message.
  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.formError.set(null);
    const { products, percent, startsOn, endsOn } = this.model();
    const dto: CreateDiscountDto = {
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
    } catch (failure) {
      this.formError.set(serverMessage(failure, 'Could not save the discount.'));
    } finally {
      this.discounts.reload();
      this.pending.set(false);
    }
  }

  protected askToConfirm(id: string, action: ConfirmAction): void {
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
  private openForm(editingId: string | null, values: DiscountFormValues): void {
    this.error.set(null);
    this.formError.set(null);
    this.confirming.set(null);
    this.minDate.set(today());
    const tours = this.products.hasValue() ? this.products.value() : [];
    const products = tours.map((tour) => ({
      id: tour.id,
      name: tour.name,
      selected: values.selectedIds.includes(tour.id),
    }));
    const publishedIds = tours.map((tour) => tour.id);
    this.unpublishedCount.set(values.selectedIds.filter((id) => !publishedIds.includes(id)).length);
    this.form().reset({
      products,
      percent: values.percent,
      startsOn: values.startsOn,
      endsOn: values.endsOn,
    });
    this.editingId.set(editingId);
    this.formOpen.set(true);
  }
}
