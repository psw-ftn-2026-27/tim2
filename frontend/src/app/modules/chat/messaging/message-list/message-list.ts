import { Component, input, output } from '@angular/core';
import { ChatMessageDto } from '../../api/chat-api-types';

@Component({
  selector: 'app-message-list',
  styleUrl: './message-list.scss',
  templateUrl: './message-list.html',
})
export class MessageList {
  // Newest first, as the server sends them; the styles put the newest at the bottom.
  readonly messages = input.required<ChatMessageDto[]>();
  readonly currentUserId = input<string | null>(null);
  readonly isPrivileged = input.required<boolean>();
  // In a chat of two there is only one other person, so their name is not repeated.
  readonly showSenders = input.required<boolean>();
  readonly mutedUserIds = input.required<string[]>();
  readonly pending = input.required<boolean>();

  readonly deleteMessage = output<string>();
  readonly muteUser = output<string>();

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB', {
      day: '2-digit',
      month: 'short',
      hour: '2-digit',
      minute: '2-digit',
    });
  }
}
