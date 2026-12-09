import { Location } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const TOKEN_KEY = 'explorer.token';
const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

export interface User {
  id: string;
  email: string;
  roles: string[];
}

interface TokenResponse {
  accessToken: string;
}

function decodeUser(token: string | null): User | null {
  if (token === null) {
    return null;
  }
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    const claim = payload[ROLE_CLAIM];
    let roles: string[] = [];
    if (typeof claim === 'string') {
      roles = [claim];
    } else if (Array.isArray(claim)) {
      roles = claim;
    }
    return { id: payload.sub, email: payload.email, roles };
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly location = inject(Location);
  private readonly token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private readonly destination = signal<string | null>(null);
  private readonly expired = signal(false);

  readonly accessToken = computed(() => this.token());
  readonly user = computed(() => decodeUser(this.token()));
  readonly isLoggedIn = computed(() => this.user() !== null);
  // True after the server turned away a signed-in user; the login page shows it above the form.
  readonly sessionExpired = computed(() => this.expired());

  rememberDestination(url: string): void {
    this.destination.set(url);
  }

  // Remembers the page in the address bar, so the user returns to it after logging in.
  // The address bar, not the router, because on a refresh it already shows the page
  // while the router is still on its way there.
  rememberCurrentPage(): void {
    this.rememberDestination(this.location.path());
  }

  takeDestination(): string {
    const url = this.destination() ?? '/';
    this.destination.set(null);
    return url;
  }

  async login(email: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/login', email, password);
  }

  async register(email: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/register', email, password);
  }

  logout(): void {
    this.token.set(null);
    localStorage.removeItem(TOKEN_KEY);
  }

  expireSession(): void {
    this.rememberCurrentPage();
    this.logout();
    this.expired.set(true);
  }

  private async authenticate(url: string, email: string, password: string): Promise<void> {
    const response = await firstValueFrom(this.http.post<TokenResponse>(url, { email, password }));
    localStorage.setItem(TOKEN_KEY, response.accessToken);
    this.token.set(response.accessToken);
    this.expired.set(false);
  }
}
