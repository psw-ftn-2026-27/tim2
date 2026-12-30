import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SendMessageDto } from '../api/chat-api-types';

const BASE_URL = '/api/chat';

// chatPath says which chat: its kind and subject, such as 'club/<id>'.
@Injectable({ providedIn: 'root' })
export class Messaging {
  private readonly http = inject(HttpClient);

  async send(chatPath: string, dto: SendMessageDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${chatPath}/messages`, dto));
  }

  async markRead(chatPath: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${chatPath}/read`, null));
  }

  async deleteMessage(chatPath: string, messageId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${chatPath}/messages/${messageId}`));
  }

  async mute(chatPath: string, userId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${chatPath}/muted/${userId}`, null));
  }

  async unmute(chatPath: string, userId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${chatPath}/muted/${userId}`));
  }
}
