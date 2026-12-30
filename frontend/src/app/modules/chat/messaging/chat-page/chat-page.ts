import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { HubConnectionBuilder } from '@microsoft/signalr';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChatChangedDto,
  ChatDto,
  ChatMessageDto,
  ChatUserDto,
  ConversationDto,
} from '../../api/chat-api-types';
import { ConversationList } from '../conversation-list/conversation-list';
import { MessageForm } from '../message-form/message-form';
import { MessageList } from '../message-list/message-list';
import { Messaging } from '../messaging';

const messagesPerPage = 50;
// The most the server returns at once.
const listedConversations = 100;

// Messages: the list of chats and the search for people on the left, the opened chat on the right.
// /chat opens none, /chat/club/:clubId and /chat/direct/:userId open one.
@Component({
  imports: [ConversationList, FormField, LoginRequired, MessageForm, MessageList, RouterLink],
  selector: 'app-chat-page',
  styleUrl: './chat-page.scss',
  templateUrl: './chat-page.html',
})
export class ChatPage {
  private readonly messaging = inject(Messaging);
  protected readonly auth = inject(Auth);

  // Both are missing on /chat.
  readonly kind = input<string>();
  readonly subjectId = input<string>();

  // The opened chat, such as 'club/<id>', or null while none is opened.
  protected readonly openedPath = computed(() => {
    const kind = this.kind();
    const subjectId = this.subjectId();
    return kind && subjectId ? `${kind}/${subjectId}` : null;
  });

  protected readonly conversations = httpResource<PageResult<ConversationDto>>(() =>
    this.auth.user() === null
      ? undefined
      : `/api/chat/conversations?page=1&pageSize=${listedConversations}`,
  );

  protected readonly searchForm = form(signal({ name: '' }));
  protected readonly searchedName = computed(() => this.searchForm.name().value().trim());

  // Searches as the user types; asks for nothing while the search bar is empty.
  protected readonly foundPeople = httpResource<ChatUserDto[]>(() => {
    const name = this.searchedName();
    return name === '' ? undefined : `/api/chat/people?name=${encodeURIComponent(name)}`;
  });

  // The page of messages and the failure of a command are kept with the chat they belong to,
  // so another chat starts at its newest messages and without the failure.
  private readonly chosenPage = signal({ path: '', page: 1 });
  private readonly failure = signal({ path: '', text: '' });

  // Page 1 holds the newest messages.
  protected readonly page = computed(() =>
    this.chosenPage().path === this.openedPath() ? this.chosenPage().page : 1,
  );
  protected readonly error = computed(() =>
    this.failure().path === this.openedPath() ? this.failure().text : '',
  );

  protected readonly chat = httpResource<ChatDto>(() => {
    const path = this.openedPath();
    return path === null ? undefined : `/api/chat/${path}`;
  });

  protected readonly messages = httpResource<PageResult<ChatMessageDto>>(() => {
    const path = this.openedPath();
    return path === null
      ? undefined
      : `/api/chat/${path}/messages?page=${this.page()}&pageSize=${messagesPerPage}`;
  });

  protected readonly mutedUserIds = computed(() =>
    this.chat.hasValue() ? this.chat.value().mutedUsers.map((user) => user.userId) : [],
  );

  protected readonly hasOlderPage = computed(
    () =>
      this.messages.hasValue() && this.page() * messagesPerPage < this.messages.value().totalCount,
  );

  private readonly loadedChat = computed(() => (this.chat.hasValue() ? this.chat.value() : null));

  protected readonly pending = signal(false);

  constructor() {
    // Opening a chat, or a message arriving while it is open, tells the server it was read. That is
    // outside the component tree, so it is an effect. Older pages do not show the new messages, so
    // nothing is marked there until the user is back on the newest page.
    effect(() => {
      const chat = this.loadedChat();
      if (chat !== null && chat.unreadCount > 0 && this.page() === 1) {
        this.markRead();
      }
    });

    // An effect, because the token (a signal) drives the connection to the chat hub, outside the
    // component tree. The connection is closed when the user leaves the page.
    effect((onCleanup) => {
      const token = this.auth.accessToken();
      if (token === null) {
        return;
      }

      const connection = new HubConnectionBuilder()
        .withUrl('/hubs/chat', { accessTokenFactory: () => token })
        .withAutomaticReconnect()
        .build();
      connection.on('ChatChanged', (change: ChatChangedDto) => this.reloadAfter(change));
      // Changes made while the connection was down are missing from the page.
      connection.onreconnected(() => this.reload());
      connection.start().catch(() => {
        // Without the connection the page still works, it only does not update by itself.
      });
      onCleanup(() => {
        connection.stop().catch(() => {
          // The connection is dropped either way.
        });
      });
    });
  }

  protected closeSearch(): void {
    this.searchForm().reset({ name: '' });
  }

  protected showPage(page: number): void {
    this.chosenPage.set({ path: this.openedPath() ?? '', page });
  }

  protected async send(text: string): Promise<void> {
    // The form is already empty, so a failure has to give the text back.
    await this.run(`Not sent: "${text}".`, async (path) => {
      await this.messaging.send(path, { text });
      this.showPage(1);
    });
  }

  protected async deleteMessage(messageId: string): Promise<void> {
    await this.run('Could not delete the message.', (path) =>
      this.messaging.deleteMessage(path, messageId),
    );
  }

  protected async mute(userId: string): Promise<void> {
    await this.run('Could not mute the user.', (path) => this.messaging.mute(path, userId));
  }

  protected async unmute(userId: string): Promise<void> {
    await this.run('Could not unmute the user.', (path) => this.messaging.unmute(path, userId));
  }

  private async markRead(): Promise<void> {
    const path = this.openedPath();
    if (path === null) {
      return;
    }
    try {
      await this.messaging.markRead(path);
      this.reload();
    } catch {
      // The messages stay unread and are marked the next time the chat loads.
    }
  }

  // Runs one command on the opened chat and reads it again, also after a failure: the user may have
  // been muted meanwhile.
  private async run(
    failureMessage: string,
    command: (path: string) => Promise<void>,
  ): Promise<void> {
    const path = this.openedPath();
    if (path === null) {
      return;
    }
    this.pending.set(true);
    this.failure.set({ path, text: '' });
    try {
      await command(path);
    } catch (failure) {
      const reason = serverMessage(failure, '');
      this.failure.set({ path, text: `${failureMessage} ${reason}`.trim() });
    } finally {
      this.reload();
      this.pending.set(false);
    }
  }

  private reloadAfter(change: ChatChangedDto): void {
    this.conversations.reload();
    if (this.chat.hasValue() && this.chat.value().key === change.key) {
      this.chat.reload();
      this.messages.reload();
    }
  }

  private reload(): void {
    this.conversations.reload();
    this.chat.reload();
    this.messages.reload();
  }
}
