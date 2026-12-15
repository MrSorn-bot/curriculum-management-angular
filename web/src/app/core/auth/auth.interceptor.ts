import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { API_BASE_URL } from '../services/api-client';
import { getStoredToken } from './auth-storage';
import { AuthStore } from './auth.store';

/**
 * Attaches the JWT to API calls and signs the user out when the backend rejects it. They are then
 * sent to login, except from the browse site, which they can keep reading as a visitor.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const authStore = inject(AuthStore);
  const isApiCall = req.url.startsWith(API_BASE_URL);
  const token = getStoredToken();

  const request =
    isApiCall && token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(request).pipe(
    catchError((error: unknown) => {
      const isLoginCall = req.url.includes('/Auth/login') || req.url.includes('/Auth/register');
      if (error instanceof HttpErrorResponse && error.status === 401 && isApiCall && !isLoginCall) {
        authStore.logout();
        // Auth/me is asked by the route guards, which decide themselves where the user may go.
        const staysHere = req.url.endsWith('/Auth/me') && req.method === 'GET';
        if (!staysHere && !router.url.startsWith('/browse')) void router.navigate(['/login']);
      }
      return throwError(() => error);
    }),
  );
};
