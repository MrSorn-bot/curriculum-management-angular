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
import { MajorMaster } from '../../core/models';
import { MajorMasterApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { FieldError } from '../../shared/ui/field-error';
import { Icon } from '../../shared/ui/icon';
import { Modal } from '../../shared/ui/modal';
import { StatusBadge } from '../../shared/ui/status-badge';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

@Component({
  selector: 'app-major-master-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule, FORM_A11Y, FieldError, Icon, Modal, StatusBadge],
  templateUrl: './major-master-list.html',
})
export class MajorMasterList {
  private readonly api = inject(MajorMasterApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly search = signal('');
  protected readonly status = signal('');
  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<MajorMaster | null>(null);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    nameTh: ['', [Validators.required, Validators.maxLength(255)]],
    nameEn: [''],
    description: [''],
    status: ['ACTIVE'],
  });

  protected readonly items = resource({
    loader: async () => (await this.api.getAll({ pageIndex: 1, pageSize: 500 })).data,
  });

  protected readonly rows = computed(() => {
    const keyword = this.search().trim().toLocaleLowerCase('th-TH');
    return (this.items.value() ?? []).filter(
      (m) =>
        (!this.status() || m.status === this.status()) &&
        (!keyword ||
          [m.nameTh, m.nameEn ?? ''].some((v) => v.toLocaleLowerCase('th-TH').includes(keyword))),
    );
  });

  protected openDialog(item: MajorMaster | null): void {
    this.editing.set(item);
    this.submitted.set(false);
    this.form.reset({
      nameTh: item?.nameTh ?? '',
      nameEn: item?.nameEn ?? '',
      description: item?.description ?? '',
      status: item?.status ?? 'ACTIVE',
    });
    this.dialogOpen.set(true);
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) return;
    const v = this.form.getRawValue();
    const payload = {
      nameTh: v.nameTh.trim(),
      nameEn: v.nameEn.trim() || null,
      description: v.description.trim() || null,
      status: v.status,
    };
    this.saving.set(true);
    try {
      const editing = this.editing();
      if (editing) await this.api.update(editing.majorMasterId, payload);
      else await this.api.create(payload);
      this.toast.success(editing ? 'แก้ไขวิชาเอก / สาขาสำเร็จ' : 'เพิ่มวิชาเอก / สาขาสำเร็จ');
      this.dialogOpen.set(false);
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ กรุณาตรวจสอบข้อมูลอีกครั้ง'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async remove(item: MajorMaster): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบวิชาเอก / สาขา',
      message: `ต้องการลบ “${item.nameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(item.majorMasterId);
      this.toast.success('ลบวิชาเอก / สาขาสำเร็จ');
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถลบข้อมูลที่มีการใช้งานอยู่ได้'));
    }
  }
}
