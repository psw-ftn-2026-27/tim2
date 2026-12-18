import { httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Auth } from '../auth/auth';
import { UnreadNotificationCountDto } from './notifications';

// The header shows this count on every page, so the read lives here instead of in a page.
@Injectable({ providedIn: 'root' })
export class UnreadNotifications {
  private readonly auth = inject(Auth);

  // Reading the user makes the count load again on every login and stop on logout.
  readonly count = httpResource<UnreadNotificationCountDto>(() =>
    this.auth.user() === null ? undefined : '/api/notifications/mine/unread-count',
  );

  reload(): void {
    this.count.reload();
  }
}
