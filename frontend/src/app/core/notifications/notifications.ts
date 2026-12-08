import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { PageResult } from '../../shared/api/page-result';
import { serverMessage } from '../../shared/util/server-message';
import { NotificationInbox } from './notification-inbox';
import { UnreadNotifications } from './unread-notifications';

// The host's mirror of the Notifications DTOs, kept next to the page like core/home's type.
export interface NotificationDto {
  id: string;
  type: 'Payment' | 'Challenge';
  title: string;
  text: string;
  link: string | null;
  createdAt: string;
  isRead: boolean;
}

export interface UnreadNotificationCountDto {
  count: number;
}

const pageSize = 20;

@Component({
  selector: 'app-notifications',
  templateUrl: './notifications.html',
})
export class Notifications {
  private readonly inbox = inject(NotificationInbox);
  private readonly router = inject(Router);
  private readonly unread = inject(UnreadNotifications);

  protected readonly page = signal(1);

  // The server returns the newest notification first.
  protected readonly notifications = httpResource<PageResult<NotificationDto>>(
    () => `/api/notifications/mine?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.notifications.value()?.totalCount ?? 0),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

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
}
