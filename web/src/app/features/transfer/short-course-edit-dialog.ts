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
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import { CourseCategory, MajorMaster } from '../../core/models';
import { CourseApi } from '../../core/services/course.service';
import { CourseCategoryApi, MajorMasterApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { isPlaceholderShortCourseCode } from '../../core/utils/labels';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

const CURRENT_THAI_YEAR = new Date().getFullYear() + 543;

function notPlaceholderCode(control: AbstractControl): ValidationErrors | null {
  return isPlaceholderShortCourseCode(String(control.value ?? '')) ? { placeholder: true } : null;
}

/** Create / edit a short course (courseType 1). Short courses carry hours but no credits. */
@Component({
  selector: 'app-short-course-edit-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Modal, FieldError],
  templateUrl: './short-course-edit-dialog.html',
})
export class ShortCourseEditDialog {
  readonly open = model(false);
  readonly courseId = input<number | null>(null);
  readonly saved = output<void>();

  private readonly courseApi = inject(CourseApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly categoryApi = inject(CourseCategoryApi);
  private readonly toast = inject(ToastService);

  protected readonly form = inject(NonNullableFormBuilder).group({
    majorMasterId: [0, Validators.min(1)],
    courseCategoryId: [0, Validators.min(1)],
    courseCode: ['', [Validators.required, Validators.maxLength(20), notPlaceholderCode]],
    courseNameTh: ['', [Validators.required, Validators.maxLength(255)]],
    courseNameEn: [''],
    courseYear: [
      CURRENT_THAI_YEAR,
      [Validators.required, Validators.min(2400), Validators.max(2700)],
    ],
    lectureHours: [0, [Validators.required, Validators.min(0)]],
    practiceHours: [0, [Validators.required, Validators.min(0)]],
    selfStudyHours: [0, [Validators.required, Validators.min(0)]],
    descriptionTh: [''],
    descriptionEn: [''],
    status: ['ACTIVE'],
  });

  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly masters = signal<MajorMaster[]>([]);
  protected readonly categories = signal<CourseCategory[]>([]);

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const id = this.courseId();
      untracked(() => void this.prepare(id));
    });
  }

  protected async changeMaster(): Promise<void> {
    this.form.controls.courseCategoryId.setValue(0);
    await this.loadCategories(Number(this.form.controls.majorMasterId.value));
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving() || this.loading()) return;
    const v = this.form.getRawValue();
    const payload = {
      courseCategoryId: Number(v.courseCategoryId),
      courseCode: v.courseCode.trim(),
      courseNameTh: v.courseNameTh.trim(),
      courseNameEn: v.courseNameEn.trim() || null,
      courseYear: Number(v.courseYear),
      credit: 0,
      lectureHours: Number(v.lectureHours),
      practiceHours: Number(v.practiceHours),
      selfStudyHours: Number(v.selfStudyHours),
      descriptionTh: v.descriptionTh.trim() || null,
      descriptionEn: v.descriptionEn.trim() || null,
      status: v.status,
      courseType: 1 as const,
    };
    this.saving.set(true);
    try {
      const id = this.courseId();
      if (id) await this.courseApi.update(id, payload);
      else await this.courseApi.create(payload);
      this.toast.success('บันทึกหลักสูตรระยะสั้นแล้ว');
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลหลักสูตรระยะสั้นไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  private async prepare(id: number | null): Promise<void> {
    this.submitted.set(false);
    this.loading.set(true);
    try {
      this.masters.set((await this.masterApi.getAll({ pageIndex: 1, pageSize: 500 })).data);
      if (!id) {
        this.form.reset();
        this.categories.set([]);
        return;
      }
      const course = await this.courseApi.getById(id);
      if (course.courseType !== 1) {
        this.toast.error('รายการที่เลือกไม่ใช่หลักสูตร/รายวิชาระยะสั้น');
        this.open.set(false);
        return;
      }
      await this.loadCategories(course.majorMasterId);
      this.form.reset({
        majorMasterId: course.majorMasterId,
        courseCategoryId: course.courseCategoryId,
        courseCode: isPlaceholderShortCourseCode(course.courseCode)
          ? ''
          : (course.courseCode ?? ''),
        courseNameTh: course.courseNameTh,
        courseNameEn: course.courseNameEn ?? '',
        courseYear: course.courseYear ?? CURRENT_THAI_YEAR,
        lectureHours: course.lectureHours,
        practiceHours: course.practiceHours,
        selfStudyHours: course.selfStudyHours,
        descriptionTh: course.descriptionTh ?? '',
        descriptionEn: course.descriptionEn ?? '',
        status: course.status,
      });
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'โหลดข้อมูลหลักสูตรระยะสั้นไม่สำเร็จ'));
    } finally {
      this.loading.set(false);
    }
  }

  private async loadCategories(majorMasterId: number): Promise<void> {
    this.categories.set(
      majorMasterId
        ? (await this.categoryApi.getAll({ majorMasterId, pageIndex: 1, pageSize: 500 })).data
        : [],
    );
  }
}
