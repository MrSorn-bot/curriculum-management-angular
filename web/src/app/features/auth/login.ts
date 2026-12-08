import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';

import { AuthStore } from '../../core/auth/auth.store';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { FORM_A11Y } from '../../shared/ui/form-a11y';
import { AuthCard } from './auth-card';

@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, RouterLink, AuthCard],
  templateUrl: './login.html',
})
export class Login {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);

  protected readonly form = inject(NonNullableFormBuilder).group({
    userNameOrEmail: ['', Validators.required],
    password: ['', Validators.required],
    rememberMe: [true],
  });
  protected readonly submitted = signal(false);
  protected readonly errorMessage = signal('');

  protected showError(name: 'userNameOrEmail' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.touched || this.submitted());
  }

  protected async submit(): Promise<void> {
    if (this.auth.loading()) return;
    this.submitted.set(true);
    this.errorMessage.set('');
    if (this.form.invalid) return;

    try {
      await this.auth.login(this.form.getRawValue());
      await this.router.navigateByUrl(this.auth.homePath(), { replaceUrl: true });
    } catch (error) {
      const unauthorized = error instanceof HttpErrorResponse && error.status === 401;
      this.errorMessage.set(
        unauthorized
          ? 'ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง'
          : getApiErrorMessage(error, 'เข้าสู่ระบบไม่สำเร็จ กรุณาลองใหม่อีกครั้ง'),
      );
    }
  }
}
