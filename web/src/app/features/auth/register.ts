import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { passwordsMatch } from '../../core/utils/validators';
import { FORM_A11Y } from '../../shared/ui/form-a11y';
import { AuthCard } from './auth-card';

type RegisterField = 'userName' | 'email' | 'phoneNumber' | 'password' | 'confirmPassword';

@Component({
  selector: 'app-register',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, RouterLink, AuthCard],
  templateUrl: './register.html',
})
export class Register {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      fullName: [''],
      userName: ['', [Validators.required, Validators.maxLength(50)]],
      email: ['', [Validators.required, Validators.email]],
      phoneNumber: ['', Validators.pattern(/^[0-9+\-\s]{0,20}$/)],
      password: ['', [Validators.required, Validators.minLength(6)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );
  protected readonly submitted = signal(false);
  protected readonly errorMessage = signal('');

  protected showError(name: RegisterField): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.touched || this.submitted());
  }

  protected mismatch(): boolean {
    return (
      this.form.hasError('passwordMismatch') &&
      (this.form.controls.confirmPassword.touched || this.submitted())
    );
  }

  protected async submit(): Promise<void> {
    if (this.auth.loading()) return;
    this.submitted.set(true);
    this.errorMessage.set('');
    if (this.form.invalid) return;

    const value = this.form.getRawValue();
    try {
      await this.auth.register({
        userName: value.userName.trim(),
        email: value.email.trim(),
        fullName: value.fullName.trim() || null,
        phoneNumber: value.phoneNumber.trim() || null,
        password: value.password,
      });
      await this.router.navigateByUrl('/browse', { replaceUrl: true });
    } catch (error) {
      this.errorMessage.set(
        getApiErrorMessage(error, 'สมัครสมาชิกไม่สำเร็จ กรุณาตรวจสอบข้อมูลแล้วลองอีกครั้ง'),
      );
    }
  }
}
