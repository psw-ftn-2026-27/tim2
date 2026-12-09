import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Auth } from '../auth';
import { authInterceptor } from '../auth-interceptor';
import { Login } from './login';

@Component({ template: '' })
class EmptyPage {}

const ROUTES = [
  { path: '', component: EmptyPage },
  { path: 'payment/cart', component: EmptyPage },
  { path: 'login', component: Login },
];

// Only the middle part of a token is read by Auth, so the other two parts can be anything.
const TOKEN = 'header.' + btoa(JSON.stringify({ sub: 'ana-id', email: 'ana@explorer.dev' })) + '.signature';

describe('Login page', () => {
  let harness: RouterTestingHarness;
  let server: HttpTestingController;

  function type(id: string, value: string): void {
    const input = harness.routeNativeElement?.querySelector<HTMLInputElement>('#' + id);
    if (!input) {
      throw new Error('No input #' + id);
    }
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  // Fills in the form, submits it and lets the fake server answer the login request.
  async function logIn(answer: (request: TestRequest) => void): Promise<void> {
    type('email', 'ana@explorer.dev');
    type('password', 'secret1');
    await harness.fixture.whenStable();
    harness.routeNativeElement?.querySelector('form')?.dispatchEvent(new Event('submit'));
    answer(server.expectOne('/api/identity/login'));
    await harness.fixture.whenStable();
  }

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(ROUTES),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    server = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  it('shows no expiry message after a wrong password (P4)', async () => {
    await harness.navigateByUrl('/login');

    await logIn((request) => request.flush(null, { status: 401, statusText: 'Unauthorized' }));

    const text = harness.routeNativeElement?.textContent;
    expect(text).toContain('Login failed. Please try again.');
    expect(text).not.toContain('Your session has expired.');
    expect(TestBed.inject(Auth).sessionExpired()).toBe(false);
  });

  it('keeps a signed-in user signed in and shows no expiry message after a wrong password on /login (P4)', async () => {
    localStorage.setItem('explorer.token', TOKEN);
    const auth = TestBed.inject(Auth);
    await harness.navigateByUrl('/login');

    await logIn((request) => request.flush(null, { status: 401, statusText: 'Unauthorized' }));

    expect(auth.isLoggedIn()).toBe(true);
    expect(TestBed.inject(Router).url).toBe('/login');
    expect(harness.routeNativeElement?.textContent).not.toContain('Your session has expired.');
  });

  it('shows the expiry message once, not again after leaving /login and coming back (P4)', async () => {
    TestBed.inject(Auth).expireSession();
    await harness.navigateByUrl('/login');
    expect(harness.routeNativeElement?.textContent).toContain('Your session has expired.');

    await harness.navigateByUrl('/payment/cart');
    await harness.navigateByUrl('/login');

    expect(harness.routeNativeElement?.textContent).not.toContain('Your session has expired.');
  });

  it('goes to the remembered page after login, and without one to the home page (P3)', async () => {
    const auth = TestBed.inject(Auth);
    const router = TestBed.inject(Router);

    auth.rememberDestination('/payment/cart');
    await harness.navigateByUrl('/login');
    await logIn((request) => request.flush({ accessToken: TOKEN }));
    expect(router.url).toBe('/payment/cart');

    auth.logout();
    await harness.navigateByUrl('/login');
    await logIn((request) => request.flush({ accessToken: TOKEN }));
    expect(router.url).toBe('/');
  });
});
