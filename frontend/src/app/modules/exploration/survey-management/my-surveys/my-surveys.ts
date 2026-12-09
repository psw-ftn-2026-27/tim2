import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SurveyDto } from '../../api/exploration-api-types';
import { SurveyManagement } from '../survey-management';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-my-surveys',
  styleUrl: './my-surveys.scss',
  templateUrl: './my-surveys.html',
})
export class MySurveys {
  protected readonly auth = inject(Auth);

  private readonly surveyManagement = inject(SurveyManagement);

  protected readonly surveys = httpResource<SurveyDto[]>(() => '/api/exploration/surveys/mine');

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async publish(surveyId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyManagement.publish(surveyId);
      this.surveys.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not publish the survey.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async close(surveyId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyManagement.close(surveyId);
      this.surveys.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not close the survey.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(surveyId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.surveyManagement.delete(surveyId);
      this.surveys.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the survey.'));
    } finally {
      this.pending.set(false);
    }
  }
}
