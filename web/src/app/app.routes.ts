import { Routes } from '@angular/router';

import { authGuard, guestGuard, landingGuard, publicGuard } from './core/auth/auth.guard';
import { MANAGEMENT_ROUTES } from './features/management.routes';
import { BROWSE_ROUTES } from './features/browse/browse.routes';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canActivate: [landingGuard], children: [] },
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'เข้าสู่ระบบ',
    loadComponent: () => import('./features/auth/login').then((m) => m.Login),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'สมัครสมาชิก',
    loadComponent: () => import('./features/auth/register').then((m) => m.Register),
  },
  {
    path: 'browse',
    canActivate: [publicGuard],
    loadComponent: () => import('./layouts/user-layout').then((m) => m.UserLayout),
    children: BROWSE_ROUTES,
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    loadComponent: () => import('./layouts/user-layout').then((m) => m.UserLayout),
    children: [
      {
        path: '',
        title: 'ข้อมูลส่วนตัว',
        loadComponent: () => import('./features/profile/profile').then((m) => m.Profile),
      },
    ],
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layouts/main-layout').then((m) => m.MainLayout),
    children: MANAGEMENT_ROUTES,
  },
  { path: '**', redirectTo: '' },
];
