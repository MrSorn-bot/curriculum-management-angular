import { Injectable, inject } from '@angular/core';

import {
  AuthResponse,
  AuthUser,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
} from '../models';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly api = inject(ApiClient);

  login(payload: LoginRequest) {
    return this.api.post<AuthResponse>('Auth/login', payload);
  }

  register(payload: RegisterRequest) {
    return this.api.post<AuthResponse>('Auth/register', payload);
  }

  getMe() {
    return this.api.get<AuthUser>('Auth/me');
  }

  updateProfile(payload: UpdateProfileRequest) {
    return this.api.put<AuthUser>('Auth/me', payload);
  }

  changePassword(payload: ChangePasswordRequest) {
    return this.api.put<void>('Auth/me/password', payload);
  }

  uploadProfileImage(file: File) {
    const formData = new FormData();
    formData.append('image', file);
    return this.api.post<{ message: string; profileImageUrl: string }>('Auth/me/image', formData);
  }

  deleteProfileImage() {
    return this.api.delete<{ message: string }>('Auth/me/image');
  }
}
