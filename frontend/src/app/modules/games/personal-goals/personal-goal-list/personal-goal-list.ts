import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, SchemaPathTree, form, min, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { ActivePersonalGoalsDto, GoalType, PersonalGoalDto } from '../../api/games-api-types';
import { PersonalGoals } from '../personal-goals';

// The deadline is a date as the date input gives it (yyyy-MM-dd).
interface NewGoalFormModel {
  type: GoalType;
  targetValue: number;
  deadline: string;
}

interface EditGoalFormModel {
  targetValue: number;
  deadline: string;
}

const EMPTY_GOAL: NewGoalFormModel = { type: 'CollectXp', targetValue: 1, deadline: '' };

function newGoalSchema(path: SchemaPathTree<NewGoalFormModel>): void {
  required(path.targetValue, { message: 'Target value is required.' });
  min(path.targetValue, 1, { message: 'Target value must be at least 1.' });
  required(path.deadline, { message: 'Deadline is required.' });
}

function editGoalSchema(path: SchemaPathTree<EditGoalFormModel>): void {
  required(path.targetValue, { message: 'Target value is required.' });
  min(path.targetValue, 1, { message: 'Target value must be at least 1.' });
  required(path.deadline, { message: 'Deadline is required.' });
}

// The date as the date input expects it (yyyy-MM-dd), in the player's local time.
function toDateInput(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

// A goal lasts until the end of the chosen day in the player's local time. The server
// expects that moment in UTC, which toISOString gives.
function endOfDay(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day, 23, 59, 59, 999).toISOString();
}

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-personal-goal-list',
  styleUrl: './personal-goal-list.scss',
  templateUrl: './personal-goal-list.html',
})
export class PersonalGoalList {
  protected readonly auth = inject(Auth);
  private readonly personalGoals = inject(PersonalGoals);

  protected readonly active = httpResource<ActivePersonalGoalsDto>(
    () => '/api/games/personal-goals/active',
  );

  protected readonly goals = computed(() => (this.active.hasValue() ? this.active.value().goals : []));

  // Today is allowed, because the goal lasts until the end of the chosen day.
  protected readonly minDate = toDateInput(new Date());

  protected readonly pending = signal(false);

  // A failed new goal is shown above the form, a failed delete above the list.
  protected readonly createError = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly completedMessage = signal<string | null>(null);

  protected readonly newGoalForm = form(signal<NewGoalFormModel>({ ...EMPTY_GOAL }), newGoalSchema);

  protected readonly editingId = signal<string | null>(null);
  protected readonly editError = signal<string | null>(null);
  protected readonly editForm = form(
    signal<EditGoalFormModel>({ targetValue: 1, deadline: '' }),
    editGoalSchema,
  );

  // A failed edit is shown above its row. When the reloaded list no longer has the goal
  // (it was completed or expired in the meantime), the message is shown above the list.
  protected readonly editedGoalShown = computed(() =>
    this.goals().some((goal) => goal.id === this.editingId()),
  );

  protected readonly deletingId = signal<string | null>(null);

  protected async create(event: Event): Promise<void> {
    event.preventDefault();
    this.clearMessages();
    this.pending.set(true);
    const value = this.newGoalForm().value();
    try {
      await this.personalGoals.create({
        type: value.type,
        targetValue: value.targetValue,
        deadline: endOfDay(value.deadline),
      });
      this.newGoalForm().reset({ ...EMPTY_GOAL });
    } catch (failure) {
      this.createError.set(serverMessage(failure, 'Could not add the goal.'));
    } finally {
      this.active.reload();
      this.pending.set(false);
    }
  }

  protected startEdit(goal: PersonalGoalDto): void {
    this.clearMessages();
    this.deletingId.set(null);
    this.editForm().reset({
      targetValue: goal.targetValue,
      deadline: toDateInput(new Date(goal.deadline)),
    });
    this.editingId.set(goal.id);
  }

  protected cancelEdit(): void {
    this.editingId.set(null);
    this.editError.set(null);
  }

  protected async save(goal: PersonalGoalDto): Promise<void> {
    this.clearMessages();
    this.pending.set(true);
    const value = this.editForm().value();
    try {
      await this.personalGoals.update(goal.id, {
        targetValue: value.targetValue,
        deadline: endOfDay(value.deadline),
      });
      this.editingId.set(null);
      // A target value equal to the progress completes the goal, so it leaves the list.
      if (value.targetValue === goal.progress) {
        this.completedMessage.set('Goal completed.');
      }
    } catch (failure) {
      this.editError.set(serverMessage(failure, 'Could not save the goal.'));
    } finally {
      this.active.reload();
      this.pending.set(false);
    }
  }

  protected askToDelete(goalId: string): void {
    this.clearMessages();
    this.editingId.set(null);
    this.deletingId.set(goalId);
  }

  protected cancelDelete(): void {
    this.deletingId.set(null);
  }

  protected async confirmDelete(goalId: string): Promise<void> {
    this.clearMessages();
    this.pending.set(true);
    try {
      await this.personalGoals.delete(goalId);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the goal.'));
    } finally {
      this.deletingId.set(null);
      this.active.reload();
      this.pending.set(false);
    }
  }

  protected goalTypeLabel(type: GoalType): string {
    switch (type) {
      case 'CollectXp':
        return 'Collect XP';
      case 'SolveQuizzes':
        return 'Solve quizzes';
      case 'SolveLocationChallenges':
        return 'Solve location challenges';
      case 'SolveSocialChallenges':
        return 'Solve social challenges';
      case 'CompleteTreasureHunts':
        return 'Complete treasure hunts';
    }
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-GB');
  }

  protected timeLeft(deadline: string): string {
    const minutes = Math.floor((new Date(deadline).getTime() - Date.now()) / 60_000);
    if (minutes < 1) {
      return 'Less than a minute';
    }
    const days = Math.floor(minutes / (24 * 60));
    const hours = Math.floor((minutes % (24 * 60)) / 60);
    if (days > 0) {
      return `${days} d ${hours} h`;
    }
    return `${hours} h ${minutes % 60} min`;
  }

  private clearMessages(): void {
    this.createError.set(null);
    this.error.set(null);
    this.editError.set(null);
    this.completedMessage.set(null);
  }
}
