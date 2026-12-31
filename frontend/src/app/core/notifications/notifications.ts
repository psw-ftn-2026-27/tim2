import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { PageResult } from '../../shared/api/page-result';
import { serverMessage } from '../../shared/util/server-message';
import { NotificationConnection } from './notification-connection';
import { NotificationInbox } from './notification-inbox';
import { UnreadNotifications } from './unread-notifications';

// The host's mirror of the Notifications DTOs, kept next to the page like core/home's type.
export interface NotificationDto {
  id: string;
  type:
    | 'GiftCard'
    | 'WalletDeposit'
    | 'TourPurchase'
    | 'Challenge'
    | 'PriceDrop'
    | 'TourPublished'
    | 'TourReview'
    | 'SurveyRecommendation'
    | 'Budget';
  title: string;
  text: string;
  link: string | null;
  createdAt: string;
  isRead: boolean;
}

export interface UnreadNotificationCountDto {
  count: number;
}

export interface NotificationTypeSettingDto {
  type:
    | 'GiftCard'
    | 'WalletDeposit'
    | 'TourPurchase'
    | 'Challenge'
    | 'PriceDrop'
    | 'TourPublished'
    | 'TourReview'
    | 'SurveyRecommendation'
    | 'Budget';
  isTurnedOn: boolean;
}

// The name of each type as the user reads it; the server sends only the type.
const typeLabels: Record<NotificationTypeSettingDto['type'], string> = {
  GiftCard: 'Gift card',
  WalletDeposit: 'Wallet deposit',
  TourPurchase: 'Tour purchase',
  Challenge: 'Challenge',
  PriceDrop: 'Price drop',
  TourPublished: 'Tour published',
  TourReview: 'Tour review',
  SurveyRecommendation: 'Survey recommendation',
  Budget: 'Budget plan',
};

const pageSize = 20;

@Component({
  selector: 'app-notifications',
  templateUrl: './notifications.html',
})
export class Notifications {
  private readonly inbox = inject(NotificationInbox);
  private readonly router = inject(Router);
  private readonly unread = inject(UnreadNotifications);
  private readonly connection = inject(NotificationConnection);

  protected readonly page = signal(1);

  // The server returns the newest notification first.
  protected readonly notifications = httpResource<PageResult<NotificationDto>>(
    () => `/api/notifications/mine?page=${this.page()}&pageSize=${pageSize}`,
  );

  // Changes made before the page opened are already in its first load.
  private readonly listChangesOnOpen = this.connection.listChanges();

  // An effect, because a notification that arrives live, or is opened from the strip, must reload the list.
  private readonly reloadOnChange = effect(() => {
    if (this.connection.listChanges() > this.listChangesOnOpen) {
      this.notifications.reload();
    }
  });

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.notifications.value()?.totalCount ?? 0),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Whether "Settings" opened the settings section; view state, not a service operation.
  protected readonly settingsOpen = signal(false);

  // No address while the section is closed, so the settings load only when it opens.
  protected readonly settings = httpResource<NotificationTypeSettingDto[]>(() =>
    this.settingsOpen() ? '/api/notifications/settings/mine' : undefined,
  );

  protected readonly settingsPending = signal(false);
  protected readonly settingsError = signal<string | null>(null);

  protected typeLabel(type: NotificationTypeSettingDto['type']): string {
    return typeLabels[type];
  }

  protected toggleSettings(): void {
    this.settingsOpen.update((open) => !open);
    this.settingsError.set(null);
  }

  protected formatTime(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }

  protected async open(notification: NotificationDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.inbox.markAsRead(notification.id);
      this.unread.reload();
      if (notification.link !== null) {
        await this.router.navigate([notification.link]);
      } else {
        this.notifications.reload();
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not open the notification.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async markAllAsRead(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.inbox.markAllAsRead();
      this.unread.reload();
      this.notifications.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not mark the notifications as read.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.inbox.delete(id);
      this.unread.reload();
      // The deleted row was the last one on a page after the first: show the previous page.
      if (this.notifications.value()?.items.length === 1 && this.page() > 1) {
        this.previousPage();
      }
      this.notifications.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the notification.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async toggleType(setting: NotificationTypeSettingDto): Promise<void> {
    this.settingsPending.set(true);
    this.settingsError.set(null);
    try {
      if (setting.isTurnedOn) {
        await this.inbox.turnOff(setting.type);
      } else {
        await this.inbox.turnOn(setting.type);
      }
    } catch (failure) {
      this.settingsError.set(serverMessage(failure, 'Could not change the notification setting.'));
    } finally {
      // Reloading after a failure too puts the switch back to the saved state.
      this.settings.reload();
      this.settingsPending.set(false);
    }
  }
}
