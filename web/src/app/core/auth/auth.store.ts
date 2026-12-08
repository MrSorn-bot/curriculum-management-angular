import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';

import {
  AuthUser,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
} from '../models';
import { AuthApi } from '../services/auth.service';
import { clearStoredAuth, getStoredToken, saveToken } from './auth-storage';

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly authApi = inject(AuthApi);

  private readonly userState = signal<AuthUser | null>(null);
  private readonly tokenState = signal<string | null>(getStoredToken());
  private readonly loadingState = signal(false);
  private initialized = false;
  private initializing: Promise<void> | null = null;

  readonly user = this.userState.asReadonly();
  readonly token = this.tokenState.asReadonly();
  readonly loading = this.loadingState.asReadonly();

  readonly isLoggedIn = computed(() => !!this.tokenState());
  readonly roles = computed<string[]>(() => this.userState()?.roles ?? []);
  readonly isStaff = computed(() => this.roles().some((r) => r === 'Staff' || r === 'Admin'));
  readonly isAdmin = computed(() => this.roles().includes('Admin'));
  readonly displayName = computed(
    () => this.userState()?.fullName || this.userState()?.userName || 'ผู้ใช้งาน',
  );
  /** Where a signed-in user lands: plain users get the browse site, staff get the dashboard. */
  readonly homePath = computed(() => (this.isStaff() ? '/dashboard' : '/browse'));

  async login(payload: LoginRequest): Promise<void> {
    this.loadingState.set(true);
    try {
      const response = await this.authApi.login(payload);
      saveToken(response.token, payload.rememberMe);
      this.tokenState.set(response.token);
      this.userState.set(response.user);
      this.initialized = true;
    } finally {
      this.loadingState.set(false);
    }
  }

  async register(payload: RegisterRequest): Promise<void> {
    this.loadingState.set(true);
    try {
      const response = await this.authApi.register(payload);
      saveToken(response.token, false);
      this.tokenState.set(response.token);
      this.userState.set(response.user);
      this.initialized = true;
    } finally {
      this.loadingState.set(false);
    }
  }

  /**
   * Loads the current user once per app start; a rejected token logs the user out.
   * Any other failure leaves it uninitialized so the next guard check tries again.
   */
  initialize(): Promise<void> {
    if (this.initialized) return Promise.resolve();
    this.initializing ??= this.loadCurrentUser();
    return this.initializing;
  }

  async updateProfile(payload: UpdateProfileRequest): Promise<AuthUser> {
    const user = await this.authApi.updateProfile(payload);
    this.userState.set(user);
    return user;
  }

  changePassword(payload: ChangePasswordRequest): Promise<void> {
    return this.authApi.changePassword(payload);
  }

  async uploadProfileImage(file: File): Promise<void> {
    const response = await this.authApi.uploadProfileImage(file);
    this.userState.update((user) =>
      user ? { ...user, profileImageUrl: response.profileImageUrl } : user,
    );
  }

  async deleteProfileImage(): Promise<void> {
    await this.authApi.deleteProfileImage();
    this.userState.update((user) => (user ? { ...user, profileImageUrl: null } : user));
  }

  logout(): void {
    clearStoredAuth();
    this.tokenState.set(null);
    this.userState.set(null);
  }

  private async loadCurrentUser(): Promise<void> {
    const token = getStoredToken();
    this.tokenState.set(token);
    if (token) {
      try {
        this.userState.set(await this.authApi.getMe());
      } catch (error) {
        this.initializing = null;
        if (!isRejectedSession(error)) {
          // Backend down or failing: keep the session (remember-me included) and ask again on the
          // next navigation instead of signing the user out because of an outage.
          console.warn('Could not load the current user, will retry on next navigation.', error);
          return;
        }
        console.warn('Stored session is no longer valid, signing out.', error);
        this.logout();
      }
    }
    this.initialized = true;
    this.initializing = null;
  }
}

/** The API answers 401/403 when the token is expired, revoked or its user is gone or inactive. */
function isRejectedSession(error: unknown): boolean {
  return error instanceof HttpErrorResponse && (error.status === 401 || error.status === 403);
}
