import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Auth } from './auth';
import { authInterceptor } from './auth-interceptor';
import { Login } from './login/login';

@Component({ template: '' })
class EmptyPage {}

// A module page that shows the user's own things, the login page and the home page.
const ROUTES = [
  { path: '', component: EmptyPage },
  { path: 'payment/cart', component: EmptyPage },
  { path: 'login', component: Login },
];

const EXPIRED_MESSAGE = 'Your session has expired. Please log in again.';

// Only the middle part of a token is read by Auth, so the other two parts can be anything.
function tokenFor(email: string): string {
  return 'header.' + btoa(JSON.stringify({ sub: 'ana-id', email })) + '.signature';
}

describe('Logout when the server answers 401', () => {
  let harness: RouterTestingHarness;
  let http: HttpClient;
  let server: HttpTestingController;

  // Sends a read the way a page does, and lets the fake server turn it away with 401.
  async function readCartAndGet401(): Promise<void> {
    http.get('/api/payment/cart').subscribe({ error: () => undefined });
    server.expectOne('/api/payment/cart').flush(null, { status: 401, statusText: 'Unauthorized' });
    await harness.fixture.whenStable();
  }

  async function start(token: string | null): Promise<void> {
    localStorage.clear();
    if (token !== null) {
      localStorage.setItem('explorer.token', token);
    }
    TestBed.configureTestingModule({
      providers: [
        provideRouter(ROUTES),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    server = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/payment/cart');
  }

  it('logs out a signed-in user, remembers the page and shows the expiry message on /login (P4)', async () => {
    await start(tokenFor('ana@explorer.dev'));
    const auth = TestBed.inject(Auth);

    await readCartAndGet401();

    expect(auth.isLoggedIn()).toBe(false);
    expect(TestBed.inject(Router).url).toBe('/login');
    expect(harness.routeNativeElement?.textContent).toContain(EXPIRED_MESSAGE);
    expect(auth.takeDestination()).toBe('/payment/cart');
  });

  it('does nothing for a signed-out user: no logout, no expiry message (P4)', async () => {
    await start(null);
    const auth = TestBed.inject(Auth);

    await readCartAndGet401();

    expect(auth.sessionExpired()).toBe(false);
    expect(TestBed.inject(Router).url).toBe('/payment/cart');
    expect(auth.takeDestination()).toBe('/');
  });
});
