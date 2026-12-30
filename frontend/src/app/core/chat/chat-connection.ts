import { Injectable, effect, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Auth } from '../auth/auth';
import { UnreadMessages } from './unread-messages';

// The live connection that keeps the count of unread messages in the header right.
// The app shell injects this service, which is what creates it.
@Injectable({ providedIn: 'root' })
export class ChatConnection {
  private readonly auth = inject(Auth);
  private readonly unread = inject(UnreadMessages);

  private connection: HubConnection | null = null;

  constructor() {
    // An effect, because the token (a signal) drives the connection, outside the component tree.
    effect(() => {
      const token = this.auth.accessToken();
      this.connection?.stop().catch(() => {
        // The old connection is dropped either way, so a failed stop needs nothing more.
      });
      this.connection = null;
      if (token === null) {
        return;
      }

      const connection = new HubConnectionBuilder()
        .withUrl('/hubs/chat', { accessTokenFactory: () => token })
        .withAutomaticReconnect()
        .build();
      // A new or a deleted message, or a chat the user has just read.
      connection.on('ChatChanged', () => this.unread.reload());
      // Messages sent while the connection was down are missing from the count.
      connection.onreconnected(() => this.unread.reload());
      connection.start().catch(() => {
        // A failed start shows no message: the count still loads with the page.
      });
      this.connection = connection;
    });
  }
}
