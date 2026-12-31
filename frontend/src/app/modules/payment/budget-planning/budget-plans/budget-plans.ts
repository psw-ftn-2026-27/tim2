import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, max, maxLength, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { BudgetPlanDto } from '../../api/payment-api-types';
import { BudgetPlanning } from '../budget-planning';

const MAX_NAME_LENGTH = 100;
const MAX_DURATION_DAYS = 366;
const MAX_AMOUNT = 1_000_000;

interface BudgetPlanFormModel {
  name: string;
  amount: number;
  startsOn: string;
  endsOn: string;
}

const emptyPlan: BudgetPlanFormModel = { name: '', amount: 1000, startsOn: '', endsOn: '' };

// Days from the first to the last one, both included. yyyy-MM-dd parses as UTC midnight.
function durationDays(startsOn: string, endsOn: string): number {
  const dayInMs = 24 * 60 * 60 * 1000;
  return (Date.parse(endsOn) - Date.parse(startsOn)) / dayInMs + 1;
}

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-budget-plans',
  styleUrl: './budget-plans.scss',
  templateUrl: './budget-plans.html',
})
export class BudgetPlans {
  protected readonly auth = inject(Auth);
  private readonly budgetPlanning = inject(BudgetPlanning);

  protected readonly plans = httpResource<BudgetPlanDto[]>(() => '/api/payment/budget-plans');

  // The same rules the server enforces, so the user sees them before pressing Save.
  protected readonly form = form(signal<BudgetPlanFormModel>(emptyPlan), (path) => {
    required(path.name, { message: 'A name is required.' });
    maxLength(path.name, MAX_NAME_LENGTH, { message: `A name can have at most ${MAX_NAME_LENGTH} characters.` });
    required(path.amount, { message: 'An amount is required.' });
    min(path.amount, 1, { message: 'The amount must be at least 1 EC.' });
    max(path.amount, MAX_AMOUNT, { message: `The amount can be at most ${MAX_AMOUNT} EC.` });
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
        return { kind: 'tooLong', message: `A plan can last at most ${MAX_DURATION_DAYS} days.` };
      }
      return undefined;
    });
  });

  // The form is open for a new plan (editingId null) or for changing an existing one.
  protected readonly formOpen = signal(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly confirmingId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB', { timeZone: 'UTC' });
  }

  protected startCreate(): void {
    this.error.set(null);
    this.confirmingId.set(null);
    this.form().reset({ ...emptyPlan });
    this.editingId.set(null);
    this.formOpen.set(true);
  }

  protected startEdit(plan: BudgetPlanDto): void {
    this.error.set(null);
    this.confirmingId.set(null);
    this.form().reset({ name: plan.name, amount: plan.amount, startsOn: plan.startsOn, endsOn: plan.endsOn });
    this.editingId.set(plan.id);
    this.formOpen.set(true);
  }

  protected cancelForm(): void {
    this.formOpen.set(false);
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    const dto = this.form().value();
    const editingId = this.editingId();
    try {
      if (editingId === null) {
        await this.budgetPlanning.create(dto);
      } else {
        await this.budgetPlanning.update(editingId, dto);
      }
      this.formOpen.set(false);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the budget plan.'));
    } finally {
      this.plans.reload();
      this.pending.set(false);
    }
  }

  protected askToConfirm(id: string): void {
    this.error.set(null);
    this.formOpen.set(false);
    this.confirmingId.set(id);
  }

  protected cancelConfirm(): void {
    this.confirmingId.set(null);
  }

  protected async delete(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.budgetPlanning.delete(id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the budget plan.'));
    } finally {
      this.plans.reload();
      this.confirmingId.set(null);
      this.pending.set(false);
    }
  }
}
