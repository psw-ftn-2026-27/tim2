import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RegisterClubDto, WithdrawRegistrationDto } from '../api/games-api-types';

const BASE_URL = '/api/games/peak-conquest-registrations';

@Injectable({ providedIn: 'root' })
export class ClubRegistration {
  private readonly http = inject(HttpClient);

  async register(dto: RegisterClubDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async withdraw(registrationId: string, dto: WithdrawRegistrationDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${registrationId}/withdraw`, dto));
  }
}
