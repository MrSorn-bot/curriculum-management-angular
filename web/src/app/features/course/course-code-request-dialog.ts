import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';

import { Course, CourseCodeRequest, CourseCurriculumUsage } from '../../core/models';
import { CourseCodeRequestApi } from '../../core/services/course.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { todayIso } from '../../core/utils/labels';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';
import { courseLabel, normalizeSearch } from './course-search';

@Component({
  selector: 'app-course-code-request-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Modal, FieldError],
  template: `
    <app-modal
      [(open)]="open"
      [heading]="editing() ? 'แก้ไขการนำรายวิชาไปใช้' : 'บันทึกการนำรายวิชาไปใช้'"
    >
      <form
        id="ccr-form"
        class="grid gap-4 sm:grid-cols-2"
        [formGroup]="form"
        (ngSubmit)="save()"
        novalidate
      >
        <div class="sm:col-span-2">
          <label class="field-label" for="ccrd-course">รายวิชา *</label>
          <input
            id="ccrd-course"
            class="input"
            list="ccrd-course-options"
            formControlName="courseText"
            [readonly]="fixedCourseId() !== null"
            placeholder="พิมพ์รหัสหรือชื่อรายวิชาแล้วเลือกจากรายการ"
            [class.input-invalid]="submitted() && !selectedCourse()"
            [invalidWhen]="submitted() && !selectedCourse()"
          />
          <datalist id="ccrd-course-options">
            @for (label of courseLabels(); track label) {
              <option [value]="label"></option>
            }
          </datalist>
          @if (submitted() && !selectedCourse()) {
            <p id="ccrd-course-error" class="field-error" role="alert">กรุณาเลือกรายวิชาจากรายการ</p>
          }
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" for="ccrd-unit">คณะ / สาขาวิชา / หน่วยงานที่นำไปใช้ *</label>
          <input
            id="ccrd-unit"
            class="input"
            list="ccrd-unit-options"
            formControlName="requesterUnit"
          />
          <datalist id="ccrd-unit-options">
            @for (u of unitOptions(); track u) {
              <option [value]="u"></option>
            }
          </datalist>
          <app-field-error [control]="form.controls.requesterUnit" [submitted]="submitted()"
            >กรุณากรอกหน่วยงาน</app-field-error
          >
        </div>
        <div>
          <label class="field-label" for="ccrd-date">วันที่</label>
          <input id="ccrd-date" class="input" type="date" formControlName="requestDate" />
        </div>
        <div>
          <label class="field-label" for="ccrd-source">ที่มา / เอกสารอ้างอิง</label>
          <input id="ccrd-source" class="input" formControlName="sourceDetail" />
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" for="ccrd-remark">หมายเหตุ</label>
          <textarea id="ccrd-remark" class="input" rows="2" formControlName="remark"></textarea>
        </div>
      </form>
      <ng-container modal-footer>
        <button type="button" class="btn btn-secondary" (click)="open.set(false)">ยกเลิก</button>
        <button
          type="submit"
          form="ccr-form"
          class="btn btn-primary"
          [attr.aria-disabled]="saving()"
        >
          {{ saving() ? 'กำลังบันทึก...' : 'บันทึก' }}
        </button>
      </ng-container>
    </app-modal>
  `,
})
export class CourseCodeRequestDialog {
  readonly open = model(false);
  readonly editing = input<CourseCodeRequest | null>(null);
  readonly courses = input<Course[]>([]);
  readonly fixedCourseId = input<number | null>(null);
  readonly unitOptions = input<string[]>([]);
  readonly usages = input<CourseCurriculumUsage[]>([]);
  readonly saved = output<void>();

  private readonly api = inject(CourseCodeRequestApi);
  private readonly toast = inject(ToastService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    courseText: [''],
    requesterUnit: ['', [Validators.required, Validators.maxLength(255)]],
    requestDate: [todayIso()],
    sourceDetail: [''],
    remark: [''],
  });
  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);

  protected readonly courseLabels = computed(() => this.courses().map(courseLabel));
  private readonly courseText = toSignal(this.form.controls.courseText.valueChanges, {
    initialValue: '',
  });
  protected readonly selectedCourse = computed(() => {
    const text = this.courseText();
    return this.courses().find((c) => courseLabel(c) === text) ?? null;
  });

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const item = this.editing();
      untracked(() => this.reset(item));
    });
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    const course = this.selectedCourse();
    if (this.form.invalid || !course || this.saving()) return;
    const v = this.form.getRawValue();
    const unitKey = normalizeSearch(v.requesterUnit);
    const fromCurriculum = this.usages().some(
      (u) => u.courseId === course.courseId && normalizeSearch(u.majorNameTh) === unitKey,
    );
    if (fromCurriculum) {
      this.toast.error('สาขานี้ใช้รายวิชานี้ในหลักสูตรอยู่แล้ว (ระบบเพิ่มให้อัตโนมัติจากโครงสร้างหลักสูตร)');
      return;
    }
    const payload = {
      courseId: course.courseId,
      requesterUnit: v.requesterUnit.trim(),
      requestDate: v.requestDate || null,
      sourceDetail: v.sourceDetail.trim() || null,
      remark: v.remark.trim() || null,
    };
    this.saving.set(true);
    try {
      const editing = this.editing();
      if (editing) await this.api.update(editing.courseCodeRequestId, payload);
      else await this.api.create(payload);
      this.toast.success('บันทึกข้อมูลแล้ว');
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      const message = getApiErrorMessage(error, '');
      this.toast.error(
        message.includes('already has a usage record')
          ? 'รายวิชาและหน่วยงานนี้มีข้อมูลการนำไปใช้อยู่แล้ว'
          : message || 'บันทึกข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ',
      );
    } finally {
      this.saving.set(false);
    }
  }

  private reset(item: CourseCodeRequest | null): void {
    this.submitted.set(false);
    const courseId = item?.courseId ?? this.fixedCourseId();
    const course = this.courses().find((c) => c.courseId === courseId);
    this.form.reset({
      courseText: course
        ? courseLabel(course)
        : item
          ? `${item.courseCode ?? ''} - ${item.courseNameTh ?? ''}`
          : '',
      requesterUnit: item?.requesterUnit ?? '',
      requestDate: item?.requestDate?.slice(0, 10) ?? todayIso(),
      sourceDetail: item?.sourceDetail ?? '',
      remark: item?.remark ?? '',
    });
  }
}
