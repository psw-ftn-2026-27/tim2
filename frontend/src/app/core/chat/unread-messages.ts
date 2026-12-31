import { httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Auth } from '../auth/auth';

// The count at the agreed address of module Chat.
export interface UnreadCountDto {
  count: number;
}

// The header shows this count on every page, so the read lives here instead of in a page.
@Injectable({ providedIn: 'root' })
export class UnreadMessages {
  private readonly auth = inject(Auth);

  // Reading the user makes the count load again on every login and stop on logout. Only an explorer chats.
  readonly count = httpResource<UnreadCountDto>(() =>
    this.auth.user()?.roles.includes('explorer')
      ? '/api/chat/conversations/unread-count'
      : undefined,
  );

  reload(): void {
    this.count.reload();
  }
}
