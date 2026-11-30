import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { CourseCategory, MajorMaster } from '../../core/models';
import { CourseCategoryApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

@Component({
  selector: 'app-course-category-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Modal, FieldError],
  template: `
    <app-modal
      [(open)]="open"
      [heading]="editing() ? 'แก้ไขประเภทรายวิชา' : 'เพิ่มประเภทรายวิชา'"
      [description]="master()?.nameTh ?? ''"
      size="sm"
    >
      <form id="category-form" class="space-y-4" [formGroup]="form" (ngSubmit)="save()" novalidate>
        <div>
          <label class="field-label" for="ccd-name">ชื่อประเภท (ไทย) *</label>
          <input id="ccd-name" class="input" formControlName="nameTh" />
          <app-field-error [control]="form.controls.nameTh" [submitted]="submitted()"
            >กรุณากรอกชื่อประเภทรายวิชา</app-field-error
          >
        </div>
        <div>
          <label class="field-label" for="ccd-name-en">ชื่อประเภท (อังกฤษ)</label>
          <input id="ccd-name-en" class="input" formControlName="nameEn" />
        </div>
        <div>
          <label class="field-label" for="ccd-desc">คำอธิบาย</label>
          <textarea id="ccd-desc" class="input" rows="3" formControlName="description"></textarea>
        </div>
        <div>
          <label class="field-label" for="ccd-status">สถานะ</label>
          <select id="ccd-status" class="input" formControlName="status">
            <option value="ACTIVE">ใช้งาน</option>
            <option value="INACTIVE">ไม่ใช้งาน</option>
          </select>
        </div>
      </form>
      <ng-container modal-footer>
        <button
          type="button"
          class="btn btn-secondary"
          [disabled]="saving()"
          (click)="open.set(false)"
        >
          ยกเลิก
        </button>
        <button
          type="submit"
          form="category-form"
          class="btn btn-primary"
          [attr.aria-disabled]="saving()"
        >
          {{ saving() ? 'กำลังบันทึก...' : 'บันทึก' }}
        </button>
      </ng-container>
    </app-modal>
  `,
})
export class CourseCategoryDialog {
  readonly open = model(false);
  readonly master = input<MajorMaster | null>(null);
  readonly editing = input<CourseCategory | null>(null);
  readonly saved = output<void>();

  private readonly api = inject(CourseCategoryApi);
  private readonly toast = inject(ToastService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    nameTh: ['', [Validators.required, Validators.maxLength(255)]],
    nameEn: [''],
    description: [''],
    status: ['ACTIVE'],
  });
  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const item = this.editing();
      untracked(() => {
        this.submitted.set(false);
        this.form.reset({
          nameTh: item?.nameTh ?? '',
          nameEn: item?.nameEn ?? '',
          description: item?.description ?? '',
          status: item?.status ?? 'ACTIVE',
        });
      });
    });
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) return;
    const v = this.form.getRawValue();
    const editing = this.editing();
    const payload = {
      majorMasterId: this.master()?.majorMasterId ?? editing?.majorMasterId ?? 0,
      nameTh: v.nameTh.trim(),
      nameEn: v.nameEn.trim() || null,
      description: v.description.trim() || null,
      status: v.status,
    };
    this.saving.set(true);
    try {
      if (editing) await this.api.update(editing.courseCategoryId, payload);
      else await this.api.create(payload);
      this.toast.success(editing ? 'แก้ไขประเภทรายวิชาสำเร็จ' : 'เพิ่มประเภทรายวิชาสำเร็จ');
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกประเภทรายวิชาไม่สำเร็จ อาจมีชื่อซ้ำในสาขานี้'));
    } finally {
      this.saving.set(false);
    }
  }
}
