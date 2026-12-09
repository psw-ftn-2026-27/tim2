import { Component, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SurveyManagement } from '../survey-management';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-create-survey',
  styleUrl: './create-survey.scss',
  templateUrl: './create-survey.html',
})
export class CreateSurvey {
  protected readonly auth = inject(Auth);

  private readonly surveyManagement = inject(SurveyManagement);
  private readonly router = inject(Router);

  private readonly model = signal({ name: '', description: '' });

  protected readonly form = form(this.model, (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.description, { message: 'Description is required.' });
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyManagement.create({
        name: this.form.name().value(),
        description: this.form.description().value(),
      });
      await this.router.navigate(['/exploration/surveys/mine']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the survey.'));
    } finally {
      this.pending.set(false);
    }
  }
}
