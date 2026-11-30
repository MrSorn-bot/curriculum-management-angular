import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { AuthStore } from '../../core/auth/auth.store';
import { SystemUser, UserRole } from '../../core/models';
import { UserApi } from '../../core/services/report.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { USER_ROLES, formatThaiDate, roleLabel } from '../../core/utils/labels';
import { debouncedSignal } from '../../core/utils/signals';
import { FieldError } from '../../shared/ui/field-error';
import { Icon } from '../../shared/ui/icon';
import { Modal } from '../../shared/ui/modal';
import { Pagination } from '../../shared/ui/pagination';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-user-management',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule, FORM_A11Y, FieldError, Icon, Modal, Pagination],
  templateUrl: './user-management.html',
})
export class UserManagement {
  private readonly api = inject(UserApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly roles = USER_ROLES;
  protected readonly roleLabel = roleLabel;
  protected readonly formatDate = formatThaiDate;

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly roleFilter = signal<UserRole | ''>('');
  protected readonly page = signal(1);
  protected readonly saving = signal(false);
  protected readonly createOpen = signal(false);
  protected readonly submitted = signal(false);
  /** Pending role choice per user id before "บันทึกสิทธิ์" is pressed. */
  protected readonly pendingRoles = signal<Record<string, UserRole>>({});

  protected readonly form = inject(NonNullableFormBuilder).group({
    userName: ['', [Validators.required, Validators.maxLength(50)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
    fullName: [''],
    phoneNumber: [''],
    role: ['User' as UserRole],
  });

  protected readonly users = resource({
    params: () => ({
      search: this.searchTerm().trim() || null,
      role: this.roleFilter() || null,
      pageIndex: this.page(),
    }),
    loader: ({ params }) => this.api.getAll({ ...params, pageSize: PAGE_SIZE }),
  });

  protected readonly rows = computed(() => this.users.value()?.data ?? []);

  protected currentRole(user: SystemUser): UserRole {
    return this.pendingRoles()[user.id] ?? (user.roles[0] as UserRole | undefined) ?? 'User';
  }

  protected roleChanged(user: SystemUser): boolean {
    return this.currentRole(user) !== (user.roles[0] ?? 'User');
  }

  protected setRole(user: SystemUser, role: UserRole): void {
    this.pendingRoles.update((r) => ({ ...r, [user.id]: role }));
  }

  protected setSearch(value: string): void {
    this.search.set(value);
    this.page.set(1);
  }

  protected setRoleFilter(value: UserRole | ''): void {
    this.roleFilter.set(value);
    this.page.set(1);
  }

  protected isSelf(user: SystemUser): boolean {
    return user.id === this.auth.user()?.id;
  }

  protected openCreate(): void {
    this.submitted.set(false);
    this.form.reset();
    this.createOpen.set(true);
  }

  protected async createUser(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) return;
    const v = this.form.getRawValue();
    await this.run(async () => {
      await this.api.create({
        userName: v.userName.trim(),
        email: v.email.trim(),
        password: v.password,
        fullName: v.fullName.trim() || null,
        phoneNumber: v.phoneNumber.trim() || null,
        role: v.role,
      });
      this.createOpen.set(false);
      this.toast.success('สร้างผู้ใช้งานแล้ว');
    }, 'สร้างผู้ใช้งานไม่สำเร็จ กรุณาตรวจสอบชื่อผู้ใช้ อีเมล และรหัสผ่าน');
  }

  protected async saveRole(user: SystemUser): Promise<void> {
    await this.run(async () => {
      await this.api.updateRole(user.id, this.currentRole(user));
      this.pendingRoles.update((r) => {
        const next = { ...r };
        delete next[user.id];
        return next;
      });
      this.toast.success('บันทึกสิทธิ์แล้ว');
    }, 'เปลี่ยนสิทธิ์ผู้ใช้งานไม่สำเร็จ');
  }

  protected async toggleStatus(user: SystemUser): Promise<void> {
    await this.run(async () => {
      await this.api.updateStatus(user.id, !user.isActive);
      this.toast.success(user.isActive ? 'ระงับผู้ใช้งานแล้ว' : 'เปิดใช้งานแล้ว');
    }, 'เปลี่ยนสถานะผู้ใช้งานไม่สำเร็จ');
  }

  protected async remove(user: SystemUser): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบผู้ใช้งาน',
      message: `ต้องการลบผู้ใช้ ${user.userName ?? user.email ?? user.id} หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    await this.run(async () => {
      await this.api.remove(user.id);
      this.toast.success('ลบผู้ใช้งานแล้ว');
    }, 'ลบผู้ใช้งานไม่สำเร็จ');
  }

  private async run(action: () => Promise<void>, fallback: string): Promise<void> {
    this.saving.set(true);
    try {
      await action();
      this.users.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, fallback));
    } finally {
      this.saving.set(false);
    }
  }
}
