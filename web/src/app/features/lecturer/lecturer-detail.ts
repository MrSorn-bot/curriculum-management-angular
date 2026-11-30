import { Location } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  resource,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { LecturerQualification } from '../../core/models';
import { LecturerApi } from '../../core/services/lecturer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { ACADEMIC_RANKS, formatThaiDate } from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { Avatar } from '../../shared/ui/avatar';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { StatusBadge } from '../../shared/ui/status-badge';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

@Component({
  selector: 'app-lecturer-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, RouterLink, Avatar, FieldError, Modal, StatusBadge],
  templateUrl: './lecturer-detail.html',
})
export class LecturerDetailPage {
  readonly lecturerId = input.required<string>();

  private readonly api = inject(LecturerApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly location = inject(Location);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly ranks = ACADEMIC_RANKS;
  protected readonly formatDate = formatThaiDate;
  protected readonly id = computed(() => toNumberOrNull(this.lecturerId()) ?? 0);

  protected readonly lecturer = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.getById(params),
  });

  protected readonly fullName = computed(() => {
    const l = this.lecturer.value();
    return l ? [l.prefixTh, l.lecturerNameTh].filter(Boolean).join(' ') : '';
  });

  protected readonly imageSaving = signal(false);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly generalOpen = signal(false);
  protected readonly qualificationOpen = signal(false);
  protected readonly editingQualification = signal<LecturerQualification | null>(null);

  protected readonly generalForm = this.fb.group({
    prefixTh: [''],
    lecturerNameTh: ['', Validators.required],
    lecturerNameEn: [''],
    position: [''],
    academicRank: [''],
    email: ['', Validators.email],
    phone: [''],
    status: ['ACTIVE'],
  });

  protected readonly qualificationForm = this.fb.group({
    degreeLevel: ['', Validators.required],
    degreeNameTh: ['', Validators.required],
    degreeNameEn: [''],
    majorFieldTh: [''],
    majorFieldEn: [''],
    universityNameTh: [''],
    universityNameEn: [''],
    graduationYear: [
      new Date().getFullYear() + 543,
      [Validators.required, Validators.min(2400), Validators.max(2700)],
    ],
    remark: [''],
  });

  protected back(): void {
    this.location.back();
  }

  protected openGeneral(): void {
    const l = this.lecturer.value();
    if (!l) return;
    this.submitted.set(false);
    this.generalForm.reset({
      prefixTh: l.prefixTh ?? '',
      lecturerNameTh: l.lecturerNameTh,
      lecturerNameEn: l.lecturerNameEn ?? '',
      position: l.position ?? '',
      academicRank: l.academicRank ?? '',
      email: l.email ?? '',
      phone: l.phone ?? '',
      status: l.status,
    });
    this.generalOpen.set(true);
  }

  protected async saveGeneral(): Promise<void> {
    this.submitted.set(true);
    if (this.generalForm.invalid || this.saving()) return;
    const v = this.generalForm.getRawValue();
    await this.run(async () => {
      await this.api.update(this.id(), {
        prefixTh: v.prefixTh.trim() || null,
        lecturerNameTh: v.lecturerNameTh.trim(),
        lecturerNameEn: v.lecturerNameEn.trim() || null,
        position: v.position.trim() || null,
        academicRank: v.academicRank || null,
        email: v.email.trim() || null,
        phone: v.phone.trim() || null,
        status: v.status,
      });
      this.generalOpen.set(false);
      this.toast.success('บันทึกข้อมูลอาจารย์แล้ว');
    }, 'บันทึกข้อมูลอาจารย์ไม่สำเร็จ');
  }

  protected openQualification(item: LecturerQualification | null): void {
    this.editingQualification.set(item);
    this.submitted.set(false);
    this.qualificationForm.reset({
      degreeLevel: item?.degreeLevel ?? '',
      degreeNameTh: item?.degreeNameTh ?? '',
      degreeNameEn: item?.degreeNameEn ?? '',
      majorFieldTh: item?.majorFieldTh ?? '',
      majorFieldEn: item?.majorFieldEn ?? '',
      universityNameTh: item?.universityNameTh ?? '',
      universityNameEn: item?.universityNameEn ?? '',
      graduationYear: item?.graduationYear ?? new Date().getFullYear() + 543,
      remark: item?.remark ?? '',
    });
    this.qualificationOpen.set(true);
  }

  protected async saveQualification(): Promise<void> {
    this.submitted.set(true);
    if (this.qualificationForm.invalid || this.saving()) return;
    const v = this.qualificationForm.getRawValue();
    const payload = {
      lecturerId: this.id(),
      degreeLevel: v.degreeLevel.trim(),
      degreeNameTh: v.degreeNameTh.trim(),
      degreeNameEn: v.degreeNameEn.trim() || null,
      majorFieldTh: v.majorFieldTh.trim() || null,
      majorFieldEn: v.majorFieldEn.trim() || null,
      universityNameTh: v.universityNameTh.trim() || null,
      universityNameEn: v.universityNameEn.trim() || null,
      graduationYear: Number(v.graduationYear),
      remark: v.remark.trim() || null,
    };
    await this.run(async () => {
      const editing = this.editingQualification();
      if (editing) await this.api.updateQualification(editing.qualificationId, payload);
      else await this.api.createQualification(payload);
      this.qualificationOpen.set(false);
      this.toast.success('บันทึกคุณวุฒิแล้ว');
    }, 'บันทึกคุณวุฒิไม่สำเร็จ');
  }

  protected async removeQualification(item: LecturerQualification): Promise<void> {
    if (!(await this.confirm.confirm({ message: 'ลบคุณวุฒินี้หรือไม่?', confirmText: 'ลบ' }))) return;
    await this.run(() => this.api.removeQualification(item.qualificationId), 'ลบคุณวุฒิไม่สำเร็จ');
  }

  protected async onImageSelected(event: Event): Promise<void> {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0];
    target.value = '';
    if (!file) return;
    if (!file.type.startsWith('image/')) {
      this.toast.error('กรุณาเลือกไฟล์รูปภาพ');
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      this.toast.error('ไฟล์รูปภาพต้องมีขนาดไม่เกิน 5 MB');
      return;
    }
    this.imageSaving.set(true);
    try {
      await this.api.uploadImage(this.id(), file);
      this.toast.success('อัปโหลดรูปอาจารย์แล้ว');
      this.lecturer.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'อัปโหลดรูปไม่สำเร็จ'));
    } finally {
      this.imageSaving.set(false);
    }
  }

  protected async removeImage(): Promise<void> {
    if (!(await this.confirm.confirm({ message: 'ลบรูปอาจารย์นี้หรือไม่?', confirmText: 'ลบ' }))) return;
    this.imageSaving.set(true);
    try {
      await this.api.removeImage(this.id());
      this.toast.success('ลบรูปอาจารย์แล้ว');
      this.lecturer.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบรูปไม่สำเร็จ'));
    } finally {
      this.imageSaving.set(false);
    }
  }

  private async run(action: () => Promise<unknown>, fallback: string): Promise<void> {
    this.saving.set(true);
    try {
      await action();
      this.lecturer.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, fallback));
    } finally {
      this.saving.set(false);
    }
  }
}
