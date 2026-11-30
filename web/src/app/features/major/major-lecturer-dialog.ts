import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { Lecturer, LecturerMajorRole } from '../../core/models';
import { LecturerApi } from '../../core/services/lecturer.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { ACADEMIC_RANKS, LECTURER_ROLE_TYPES, todayIso } from '../../core/utils/labels';
import { Avatar } from '../../shared/ui/avatar';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

export type MajorLecturerDialogMode = 'choice' | 'existing' | 'new' | 'role';

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

@Component({
  selector: 'app-major-lecturer-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, FormsModule, Modal, Avatar, FieldError],
  templateUrl: './major-lecturer-dialog.html',
})
export class MajorLecturerDialog {
  readonly mode = model<MajorLecturerDialogMode | null>(null);
  readonly majorId = input.required<number>();
  readonly majorName = input('');
  readonly role = input<LecturerMajorRole | null>(null);
  readonly saved = output<void>();

  private readonly api = inject(LecturerApi);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly roleTypes = LECTURER_ROLE_TYPES;
  protected readonly ranks = ACADEMIC_RANKS;

  protected readonly roleForm = this.fb.group({
    roleType: ['', Validators.required],
    startDate: [todayIso(), Validators.required],
    remark: [''],
  });

  protected readonly lecturerForm = this.fb.group({
    prefixTh: [''],
    lecturerNameTh: ['', Validators.required],
    lecturerNameEn: [''],
    position: [''],
    academicRank: [''],
    email: ['', Validators.email],
    phone: [''],
    status: ['ACTIVE'],
  });

  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly candidates = signal<Lecturer[]>([]);
  protected readonly candidateSearch = signal('');
  protected readonly selectedLecturerId = signal<number | null>(null);
  protected readonly image = signal<File | null>(null);
  protected readonly imagePreview = signal('');

  protected readonly filteredCandidates = computed(() => {
    const q = this.candidateSearch().trim().toLowerCase();
    return this.candidates().filter(
      (x) =>
        !q ||
        [x.lecturerNameTh, x.lecturerNameEn, x.email].some((v) => v?.toLowerCase().includes(q)),
    );
  });

  protected readonly open = computed(() => this.mode() !== null);
  protected readonly heading = computed(() => {
    switch (this.mode()) {
      case 'existing':
        return 'เลือกอาจารย์ที่มีอยู่';
      case 'new':
        return 'เพิ่มอาจารย์ใหม่';
      case 'role':
        return 'แก้ไขบทบาท';
      default:
        return `เพิ่มอาจารย์ใน “${this.majorName()}”`;
    }
  });

  constructor() {
    effect(() => {
      const mode = this.mode();
      if (mode === null) return;
      untracked(() => this.prepare(mode));
    });
    inject(DestroyRef).onDestroy(() => this.setImage(null));
  }

  protected setOpen(open: boolean): void {
    if (!open) this.mode.set(null);
  }

  protected async goExisting(): Promise<void> {
    this.mode.set('existing');
    try {
      this.candidates.set((await this.api.getAll({ pageIndex: 1, pageSize: 500 })).data);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถโหลดรายชื่ออาจารย์ได้'));
    }
  }

  protected onImageSelected(event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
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
    this.setImage(file);
  }

  protected setImage(file: File | null): void {
    const previous = this.imagePreview();
    if (previous) URL.revokeObjectURL(previous);
    this.image.set(file);
    this.imagePreview.set(file ? URL.createObjectURL(file) : '');
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.submitted.set(true);
    const mode = this.mode();
    if (this.roleForm.invalid || (mode === 'new' && this.lecturerForm.invalid)) return;
    if (mode === 'existing' && !this.selectedLecturerId()) {
      this.toast.error('กรุณาเลือกอาจารย์');
      return;
    }
    const role = this.roleForm.getRawValue();
    const payloadRole = { ...role, remark: role.remark.trim() || null };

    this.saving.set(true);
    try {
      if (mode === 'existing') {
        await this.api.addExistingToMajor(this.majorId(), {
          lecturerId: this.selectedLecturerId() ?? 0,
          ...payloadRole,
        });
        this.toast.success('เพิ่มอาจารย์เข้าวิชาเอกแล้ว');
      } else if (mode === 'new') {
        const v = this.lecturerForm.getRawValue();
        const created = await this.api.createForMajor(this.majorId(), {
          prefixTh: v.prefixTh.trim() || null,
          lecturerNameTh: v.lecturerNameTh.trim(),
          lecturerNameEn: v.lecturerNameEn.trim() || null,
          position: v.position.trim() || null,
          academicRank: v.academicRank || null,
          email: v.email.trim() || null,
          phone: v.phone.trim() || null,
          status: v.status,
          ...payloadRole,
        });
        const image = this.image();
        if (image) {
          try {
            await this.api.uploadImage(created.lecturerId, image);
          } catch (error) {
            console.error('Lecturer image upload failed', error);
            this.toast.error('สร้างอาจารย์แล้ว แต่อัปโหลดรูปไม่สำเร็จ เพิ่มรูปภายหลังได้ที่หน้ารายละเอียดอาจารย์');
          }
        }
        this.toast.success('สร้างอาจารย์และเพิ่มเข้าวิชาเอกแล้ว');
      } else if (mode === 'role') {
        const item = this.role();
        if (!item) return;
        await this.api.updateRole(item.lecturerMajorRoleId, {
          lecturerId: item.lecturerId,
          majorId: this.majorId(),
          ...payloadRole,
        });
        this.toast.success('แก้ไขบทบาทแล้ว');
      }
      this.saved.emit();
      this.mode.set(null);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  private prepare(mode: MajorLecturerDialogMode): void {
    this.submitted.set(false);
    if (mode === 'choice') {
      this.roleForm.reset({ roleType: '', startDate: todayIso(), remark: '' });
      this.lecturerForm.reset();
      this.selectedLecturerId.set(null);
      this.candidateSearch.set('');
      this.setImage(null);
    }
    if (mode === 'role') {
      const item = this.role();
      this.roleForm.reset({
        roleType: item?.roleType ?? '',
        startDate: item?.startDate?.slice(0, 10) ?? todayIso(),
        remark: item?.remark ?? '',
      });
    }
  }
}
