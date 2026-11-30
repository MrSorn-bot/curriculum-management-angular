import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { UserRole } from '../models';
import { AuthStore } from './auth.store';

/*
 * These guards only hide pages. Real access control lives in the API policies
 * (ReadOnly / StaffOnly / AdminOnly), which reject requests from the wrong role.
 */

/*
 * inject() only works synchronously: the injection context is gone after the first `await`,
 * so every guard must resolve its dependencies before awaiting anything.
 */

export const authGuard: CanActivateFn = async () => {
  const authStore = inject(AuthStore);
  const router = inject(Router);
  await authStore.initialize();
  return authStore.isLoggedIn() ? true : router.createUrlTree(['/login']);
};

export const guestGuard: CanActivateFn = async () => {
  const authStore = inject(AuthStore);
  const router = inject(Router);
  await authStore.initialize();
  return authStore.isLoggedIn() ? router.createUrlTree([authStore.homePath()]) : true;
};

export function roleGuard(allowed: readonly UserRole[]): CanActivateFn {
  return async () => {
    const authStore = inject(AuthStore);
    const router = inject(Router);
    await authStore.initialize();
    if (!authStore.isLoggedIn()) return router.createUrlTree(['/login']);
    const hasRole = authStore.roles().some((role) => allowed.includes(role as UserRole));
    return hasRole ? true : router.createUrlTree([authStore.homePath()]);
  };
}

export const staffGuard = roleGuard(['Staff', 'Admin']);
export const adminGuard = roleGuard(['Admin']);
