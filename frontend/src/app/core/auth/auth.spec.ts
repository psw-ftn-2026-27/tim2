import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Auth } from './auth';

// Only the middle part of a token is read by Auth, so the other two parts can be anything.
// exp is the expiry time in seconds, as the server writes it.
function tokenExpiringAt(expiresAtMs: number): string {
  const payload = { sub: 'ana-id', email: 'ana@explorer.dev', exp: Math.floor(expiresAtMs / 1000) };
  return 'header.' + btoa(JSON.stringify(payload)) + '.signature';
}

describe('Auth with a stored token', () => {
  function start(token: string): Auth {
    localStorage.clear();
    localStorage.setItem('explorer.token', token);
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    return TestBed.inject(Auth);
  }

  it('treats a token whose time has passed as signed out and as an expired session (P4)', () => {
    const auth = start(tokenExpiringAt(Date.now() - 60_000));

    expect(auth.isLoggedIn()).toBe(false);
    expect(auth.accessToken()).toBeNull();
    expect(auth.sessionExpired()).toBe(true);
    expect(localStorage.getItem('explorer.token')).toBeNull();
  });

  it('keeps a user signed in while the token is still valid', () => {
    const auth = start(tokenExpiringAt(Date.now() + 60 * 60_000));

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.sessionExpired()).toBe(false);
  });
});
