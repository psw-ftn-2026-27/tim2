import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { NotificationTypeSettingDto } from './notifications';

const BASE_URL = '/api/notifications';

@Injectable({ providedIn: 'root' })
export class NotificationInbox {
  private readonly http = inject(HttpClient);

  async markAsRead(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/read`, null));
  }

  async markAllAsRead(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/mine/read`, null));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }

  async turnOff(type: NotificationTypeSettingDto['type']): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/settings/mine/${type}/turn-off`, null));
  }

  async turnOn(type: NotificationTypeSettingDto['type']): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/settings/mine/${type}/turn-on`, null));
  }
}
