import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { pairwise, startWith } from 'rxjs';

import { CourseCategory, CourseType, CreateCourseRequest, MajorMaster } from '../../core/models';
import { NavigationHistory } from '../../core/navigation/navigation-history';
import { CourseApi } from '../../core/services/course.service';
import { CourseCategoryApi, MajorMasterApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import {
  COURSE_TYPE_OPTIONS,
  DEFAULT_COURSE_HOURS,
  defaultCredit,
  totalCourseHours,
} from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { FieldError } from '../../shared/ui/field-error';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

/** Short courses have their own page, so this form only offers normal courses and internships. */
const TYPE_OPTIONS = COURSE_TYPE_OPTIONS.filter((o) => o.value !== 1);

@Component({
  selector: 'app-course-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, BackButton, FieldError],
  templateUrl: './course-form.html',
})
export class CourseForm implements OnInit {
  readonly courseId = input<string>();
  readonly majorMasterId = input<string>();
  readonly courseCategoryId = input<string>();

  private readonly router = inject(Router);
  private readonly history = inject(NavigationHistory);
  private readonly courseApi = inject(CourseApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly categoryApi = inject(CourseCategoryApi);
  private readonly toast = inject(ToastService);

  protected readonly typeOptions = TYPE_OPTIONS;
  protected readonly editId = computed(() => toNumberOrNull(this.courseId()));
  private readonly contextMasterId = computed(() => toNumberOrNull(this.majorMasterId()));
  private readonly contextCategoryId = computed(() => toNumberOrNull(this.courseCategoryId()));
  /** Coming from a chosen master + category on the course list, the context is fixed. */
  protected readonly contextLocked = computed(
    () => !this.editId() && !!this.contextMasterId() && !!this.contextCategoryId(),
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    majorMasterId: [0, Validators.min(1)],
    courseCategoryId: [0, Validators.min(1)],
    courseCode: ['', [Validators.required, Validators.maxLength(20)]],
    courseNameTh: ['', [Validators.required, Validators.maxLength(255)]],
    courseNameEn: [''],
    courseYear: [null as number | null, [Validators.min(2400), Validators.max(2700)]],
    status: ['ACTIVE'],
    courseType: [0 as CourseType],
    credit: [defaultCredit(0), [Validators.required, Validators.min(0)]],
    lectureHours: [DEFAULT_COURSE_HOURS.lectureHours, [Validators.required, Validators.min(0)]],
    practiceHours: [DEFAULT_COURSE_HOURS.practiceHours, [Validators.required, Validators.min(0)]],
    selfStudyHours: [DEFAULT_COURSE_HOURS.selfStudyHours, [Validators.required, Validators.min(0)]],
    internshipHours: [0, Validators.min(0)],
    descriptionTh: [''],
    descriptionEn: [''],
  });

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly masters = signal<MajorMaster[]>([]);
  protected readonly categories = signal<CourseCategory[]>([]);

  private readonly courseType = toSignal(this.form.controls.courseType.valueChanges, {
    initialValue: 0 as CourseType,
  });
  protected readonly isInternship = computed(() => Number(this.courseType()) === 2);
  private readonly masterValue = toSignal(this.form.controls.majorMasterId.valueChanges, {
    initialValue: 0,
  });
  private readonly categoryValue = toSignal(this.form.controls.courseCategoryId.valueChanges, {
    initialValue: 0,
  });
  protected readonly masterName = computed(
    () => this.masters().find((m) => m.majorMasterId === Number(this.masterValue()))?.nameTh ?? '-',
  );
  protected readonly categoryName = computed(
    () =>
      this.categories().find((c) => c.courseCategoryId === Number(this.categoryValue()))?.nameTh ??
      '-',
  );

  constructor() {
    // On a new course, switching type swaps in that type's default credit (3 normal / 6 internship).
    this.form.controls.courseType.valueChanges
      .pipe(startWith(this.form.controls.courseType.value), pairwise(), takeUntilDestroyed())
      .subscribe(([previous, next]) => {
        const credit = this.form.controls.credit;
        if (
          !this.editId() &&
          Number(credit.value) === defaultCredit(Number(previous) as CourseType)
        ) {
          credit.setValue(defaultCredit(Number(next) as CourseType));
        }
      });
  }

  async ngOnInit(): Promise<void> {
    try {
      this.masters.set(
        (await this.masterApi.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' })).data,
      );
      const id = this.editId();
      if (!id) {
        const masterId = this.contextMasterId();
        if (masterId) {
          this.form.controls.majorMasterId.setValue(masterId);
          await this.loadCategories(masterId);
          const categoryId = this.contextCategoryId();
          if (categoryId && this.categories().some((c) => c.courseCategoryId === categoryId)) {
            this.form.controls.courseCategoryId.setValue(categoryId);
          }
        }
        return;
      }
      const course = await this.courseApi.getById(id);
      if (course.courseType === 1) {
        this.toast.error('รายการนี้เป็นหลักสูตรระยะสั้น กรุณาจัดการจากหน้าหลักสูตรระยะสั้น');
        await this.router.navigate(['/short-course-transfers']);
        return;
      }
      await this.loadCategories(course.majorMasterId);
      this.form.reset({
        majorMasterId: course.majorMasterId,
        courseCategoryId: course.courseCategoryId,
        courseCode: course.courseCode ?? '',
        courseNameTh: course.courseNameTh,
        courseNameEn: course.courseNameEn ?? '',
        courseYear: course.courseYear,
        status: course.status,
        courseType: course.courseType,
        credit: course.credit,
        lectureHours: course.lectureHours,
        practiceHours: course.practiceHours,
        selfStudyHours: course.selfStudyHours,
        internshipHours: totalCourseHours(course),
        descriptionTh: course.descriptionTh ?? '',
        descriptionEn: course.descriptionEn ?? '',
      });
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถโหลดข้อมูลรายวิชาได้'));
    } finally {
      this.loading.set(false);
    }
  }

  protected async changeMaster(): Promise<void> {
    this.form.controls.courseCategoryId.setValue(0);
    await this.loadCategories(Number(this.form.controls.majorMasterId.value));
  }

  /** Course list of the form's major and category: where "ย้อนกลับ" goes when opened directly. */
  protected readonly backQuery = computed(() => ({
    majorMasterId: this.contextMasterId() || undefined,
    courseCategoryId: this.contextCategoryId() || undefined,
  }));

  /** Cancel and after-save: back to the page the form was opened from. */
  protected async back(): Promise<void> {
    const v = this.form.getRawValue();
    await this.history.back(
      this.router.createUrlTree(['/courses'], {
        queryParams: {
          majorMasterId: v.majorMasterId || this.contextMasterId() || undefined,
          courseCategoryId: v.courseCategoryId || this.contextCategoryId() || undefined,
        },
      }),
    );
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const internship = Number(v.courseType) === 2;
    const payload: CreateCourseRequest = {
      courseCategoryId: Number(v.courseCategoryId),
      courseCode: v.courseCode.trim(),
      courseNameTh: v.courseNameTh.trim(),
      courseNameEn: v.courseNameEn.trim() || null,
      courseYear:
        v.courseYear === null || (v.courseYear as unknown) === '' ? null : Number(v.courseYear),
      credit: Number(v.credit),
      // Internship hours are stored as practice hours.
      lectureHours: internship ? 0 : Number(v.lectureHours),
      practiceHours: internship ? Number(v.internshipHours) : Number(v.practiceHours),
      selfStudyHours: internship ? 0 : Number(v.selfStudyHours),
      descriptionTh: v.descriptionTh.trim() || null,
      descriptionEn: v.descriptionEn.trim() || null,
      status: v.status,
      courseType: Number(v.courseType) as CourseType,
    };
    this.saving.set(true);
    try {
      const id = this.editId();
      if (id) await this.courseApi.update(id, payload);
      else await this.courseApi.create(payload);
      this.toast.success(id ? 'แก้ไขรายวิชาสำเร็จ' : 'เพิ่มรายวิชาสำเร็จ');
      await this.back();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลรายวิชาไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  private async loadCategories(majorMasterId: number): Promise<void> {
    this.categories.set(
      majorMasterId
        ? (
            await this.categoryApi.getAll({
              majorMasterId,
              pageIndex: 1,
              pageSize: 500,
              status: 'ACTIVE',
            })
          ).data
        : [],
    );
  }
}
