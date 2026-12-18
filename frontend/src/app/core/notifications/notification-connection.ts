import { Injectable, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Auth } from '../auth/auth';
import { NotificationDto } from './notifications';
import { UnreadNotifications } from './unread-notifications';

// How long the strip under the header stays before it hides itself.
const stripMilliseconds = 8_000;

// The live connection to the server's notification hub, open while a user is logged in.
// The app shell injects this service, which is what creates it.
@Injectable({ providedIn: 'root' })
export class NotificationConnection {
  private readonly auth = inject(Auth);
  private readonly unread = inject(UnreadNotifications);

  private connection: HubConnection | null = null;
  private hideTimer: ReturnType<typeof setTimeout> | undefined;

  // The notification shown in the strip under the header, until it is opened, dismissed or hides itself.
  readonly latest = signal<NotificationDto | null>(null);
  // Grows whenever the notifications list changed outside its page, so the page reloads it.
  readonly listChanges = signal(0);

  constructor() {
    // An effect, because the token (a signal) drives the connection, outside the component tree.
    effect(() => {
      const token = this.auth.accessToken();
      this.connection?.stop().catch(() => {
        // The old connection is dropped either way, so a failed stop needs nothing more.
      });
      this.connection = null;
      if (token === null) {
        this.dismiss();
        return;
      }

      const connection = new HubConnectionBuilder()
        .withUrl('/hubs/notifications', { accessTokenFactory: () => token })
        .withAutomaticReconnect()
        .build();
      connection.on('NotificationReceived', (notification: NotificationDto) => {
        this.show(notification);
        this.listChanged();
        this.unread.reload();
      });
      // Notifications sent while the connection was down are missing from the count.
      connection.onreconnected(() => this.unread.reload());
      connection.start().catch(() => {
        // A failed start shows no message: the bell and the list still load as before.
      });
      this.connection = connection;
    });
  }

  dismiss(): void {
    clearTimeout(this.hideTimer);
    this.latest.set(null);
  }

  listChanged(): void {
    this.listChanges.update((count) => count + 1);
  }

  // A one-off timer instead of setInterval: the strip hides once, like a notification on a phone.
  private show(notification: NotificationDto): void {
    clearTimeout(this.hideTimer);
    this.latest.set(notification);
    this.hideTimer = setTimeout(() => this.latest.set(null), stripMilliseconds);
  }
}
