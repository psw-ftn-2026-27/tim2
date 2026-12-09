import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { Auth } from './auth';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(Auth);
  const router = inject(Router);
  const token = auth.accessToken();
  if (token === null) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    // A 401 for a signed-in user means the login has expired. The check on the token makes
    // only the first of several turned-away requests log out and remember the page. A 401 from
    // login or registration is a wrong password or email, not an expired login.
    tap({
      error: (failure: unknown) => {
        if (
          failure instanceof HttpErrorResponse &&
          failure.status === 401 &&
          !request.url.startsWith('/api/identity/') &&
          auth.accessToken() === token
        ) {
          auth.expireSession();
          void router.navigate(['/login']);
        }
      },
    }),
  );
};
