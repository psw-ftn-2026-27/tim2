import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ConversationDto } from '../../api/chat-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-conversation-list',
  styleUrl: './conversation-list.scss',
  templateUrl: './conversation-list.html',
})
export class ConversationList {
  readonly conversations = input.required<ConversationDto[]>();
  // The kind and subject of the opened chat, such as 'club/<id>', or null while none is opened.
  readonly openedPath = input.required<string | null>();

  protected path(conversation: ConversationDto): string {
    return `${conversation.kind.toLowerCase()}/${conversation.subjectId}`;
  }

  // Today's messages show the time, older ones the date.
  protected formatDate(value: string): string {
    const date = new Date(value);
    return date.toDateString() === new Date().toDateString()
      ? date.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })
      : date.toLocaleDateString('en-GB', { day: '2-digit', month: 'short' });
  }
}
