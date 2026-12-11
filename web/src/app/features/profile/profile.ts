import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { formatThaiDate, roleLabel } from '../../core/utils/labels';
import { passwordsMatch } from '../../core/utils/validators';
import { Avatar } from '../../shared/ui/avatar';
import { BackButton } from '../../shared/ui/back-button';
import { FieldError } from '../../shared/ui/field-error';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Avatar, BackButton, FieldError],
  templateUrl: './profile.html',
})
export class Profile {
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly auth = inject(AuthStore);

  protected readonly roleText = computed(() => this.auth.roles().map(roleLabel).join(', ') || '-');
  protected readonly createdAt = computed(() => formatThaiDate(this.auth.user()?.createdAt));

  protected readonly profileForm = this.fb.group({
    fullName: [''],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
  });

  protected readonly passwordForm = this.fb.group(
    {
      currentPassword: ['', Validators.required],
      password: ['', [Validators.required, Validators.minLength(6)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  protected readonly profileSubmitted = signal(false);
  protected readonly passwordSubmitted = signal(false);
  protected readonly savingProfile = signal(false);
  protected readonly savingPassword = signal(false);
  protected readonly savingImage = signal(false);

  constructor() {
    effect(() => {
      const user = this.auth.user();
      if (!user) return;
      untracked(() =>
        this.profileForm.reset({
          fullName: user.fullName ?? '',
          email: user.email ?? '',
          phoneNumber: user.phoneNumber ?? '',
        }),
      );
    });
  }

  protected async onImageSelected(event: Event): Promise<void> {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0];
    target.value = '';
    if (!file) return;
    if (!ALLOWED_IMAGE_TYPES.includes(file.type)) {
      this.toast.error('รองรับเฉพาะไฟล์ JPG, PNG และ WEBP');
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      this.toast.error('ไฟล์รูปภาพต้องมีขนาดไม่เกิน 5 MB');
      return;
    }
    this.savingImage.set(true);
    try {
      await this.auth.uploadProfileImage(file);
      this.toast.success('อัปโหลดรูปโปรไฟล์เรียบร้อยแล้ว');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'อัปโหลดรูปโปรไฟล์ไม่สำเร็จ'));
    } finally {
      this.savingImage.set(false);
    }
  }

  protected async removeImage(): Promise<void> {
    this.savingImage.set(true);
    try {
      await this.auth.deleteProfileImage();
      this.toast.success('ลบรูปโปรไฟล์เรียบร้อยแล้ว');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบรูปโปรไฟล์ไม่สำเร็จ'));
    } finally {
      this.savingImage.set(false);
    }
  }

  protected async saveProfile(): Promise<void> {
    this.profileSubmitted.set(true);
    if (this.profileForm.invalid || this.savingProfile()) return;
    const v = this.profileForm.getRawValue();
    this.savingProfile.set(true);
    try {
      await this.auth.updateProfile({
        email: v.email.trim(),
        fullName: v.fullName.trim() || null,
        phoneNumber: v.phoneNumber.trim() || null,
      });
      this.toast.success('บันทึกข้อมูลส่วนตัวเรียบร้อยแล้ว');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลส่วนตัวไม่สำเร็จ'));
    } finally {
      this.savingProfile.set(false);
    }
  }

  protected passwordMismatch(): boolean {
    return (
      this.passwordForm.hasError('passwordMismatch') &&
      (this.passwordForm.controls.confirmPassword.touched || this.passwordSubmitted())
    );
  }

  protected async changePassword(): Promise<void> {
    this.passwordSubmitted.set(true);
    if (this.passwordForm.invalid || this.savingPassword()) return;
    const v = this.passwordForm.getRawValue();
    this.savingPassword.set(true);
    try {
      await this.auth.changePassword({
        currentPassword: v.currentPassword,
        newPassword: v.password,
      });
      // Changing the password rotates the backend security stamp, so the current token is now invalid.
      this.toast.success('เปลี่ยนรหัสผ่านเรียบร้อยแล้ว กรุณาเข้าสู่ระบบใหม่');
      this.auth.logout();
      await this.router.navigate(['/login']);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'เปลี่ยนรหัสผ่านไม่สำเร็จ'));
    } finally {
      this.savingPassword.set(false);
    }
  }
}
