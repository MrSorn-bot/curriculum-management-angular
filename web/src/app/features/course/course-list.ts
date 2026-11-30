import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { Course, CourseCategory } from '../../core/models';
import { CourseApi } from '../../core/services/course.service';
import { CourseCategoryApi, MajorMasterApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { courseReference, courseTypeLabel, creditNotation } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { focusOnViewChange } from '../../shared/ui/focus-on-view-change';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CourseCategoryDialog } from './course-category-dialog';
import { CourseDetailDialog } from './course-detail-dialog';

/** Three-step browser: major master → course category → courses. Step state lives in the URL. */
@Component({
  selector: 'app-course-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    Icon,
    PdfActions,
    StatusBadge,
    CourseCategoryDialog,
    CourseDetailDialog,
  ],
  templateUrl: './course-list.html',
})
export class CourseList {
  /** Query params `?majorMasterId=&courseCategoryId=`. */
  readonly majorMasterId = input<string>();
  readonly courseCategoryId = input<string>();

  private readonly router = inject(Router);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly categoryApi = inject(CourseCategoryApi);
  private readonly courseApi = inject(CourseApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly typeLabel = courseTypeLabel;
  protected readonly credits = creditNotation;
  protected readonly codeOf = (c: Course) =>
    courseReference(c.courseId, c.courseCode, c.courseType);

  protected readonly masterId = computed(() => toNumberOrNull(this.majorMasterId()));
  protected readonly categoryId = computed(() => toNumberOrNull(this.courseCategoryId()));

  protected readonly masterSearch = signal('');
  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search, 250);
  protected readonly status = signal<'' | 'ACTIVE' | 'INACTIVE'>('');

  protected readonly categoryDialogOpen = signal(false);
  protected readonly editingCategory = signal<CourseCategory | null>(null);
  protected readonly detailOpen = signal(false);
  protected readonly detailCourse = signal<Course | null>(null);

  protected readonly masters = resource({
    loader: async () =>
      (await this.masterApi.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' })).data,
  });

  protected readonly categories = resource({
    params: () => this.masterId() ?? undefined,
    loader: async ({ params }) =>
      (await this.categoryApi.getAll({ majorMasterId: params, pageIndex: 1, pageSize: 500 })).data,
  });

  protected readonly courses = resource({
    params: () => {
      const courseCategoryId = this.categoryId();
      if (!courseCategoryId) return undefined;
      return {
        courseCategoryId,
        status: this.status() || null,
        search: this.searchTerm().trim() || null,
      };
    },
    loader: async ({ params }) =>
      (
        await this.courseApi.getAll({
          ...params,
          excludeShortCourses: true,
          pageIndex: 1,
          pageSize: 500,
        })
      ).data,
  });

  protected readonly master = computed(
    () => this.masters.value()?.find((m) => m.majorMasterId === this.masterId()) ?? null,
  );
  protected readonly category = computed(
    () => this.categories.value()?.find((c) => c.courseCategoryId === this.categoryId()) ?? null,
  );
  protected readonly step = computed<1 | 2 | 3>(() =>
    !this.master() ? 1 : !this.category() ? 2 : 3,
  );

  protected readonly filteredMasters = computed(() => {
    const keyword = this.masterSearch().trim().toLocaleLowerCase('th-TH');
    const list = this.masters.value() ?? [];
    return keyword
      ? list.filter((m) =>
          [m.nameTh, m.nameEn ?? ''].some((v) => v.toLocaleLowerCase('th-TH').includes(keyword)),
        )
      : list;
  });

  protected readonly categoryOrderOptions = computed(() =>
    (this.categories.value() ?? []).map((_, i) => i + 1),
  );
  protected readonly pdfParams = computed(() => ({
    majorMasterId: this.masterId(),
    courseCategoryId: this.categoryId(),
    search: this.searchTerm().trim() || null,
    status: this.status() || null,
  }));
  protected readonly formQuery = computed(() => ({
    majorMasterId: this.masterId() ?? undefined,
    courseCategoryId: this.categoryId() ?? undefined,
  }));

  protected readonly steps = [
    { n: 1, label: 'วิชาเอก / สาขา' },
    { n: 2, label: 'ประเภทรายวิชา' },
    { n: 3, label: 'รายวิชา' },
  ] as const;

  constructor() {
    focusOnViewChange(() => `course-step${this.step()}`);
  }

  protected goTo(majorMasterId: number | null, courseCategoryId: number | null = null): void {
    this.search.set('');
    this.status.set('');
    void this.router.navigate([], {
      queryParams: {
        majorMasterId: majorMasterId ?? undefined,
        courseCategoryId: courseCategoryId ?? undefined,
      },
      replaceUrl: true,
    });
  }

  protected openCategory(item: CourseCategory | null): void {
    this.editingCategory.set(item);
    this.categoryDialogOpen.set(true);
  }

  protected showDetail(course: Course): void {
    this.detailCourse.set(course);
    this.detailOpen.set(true);
  }

  protected async reorderCategory(item: CourseCategory, value: string): Promise<void> {
    const newOrder = Number(value);
    if (newOrder === item.sortOrder) return;
    try {
      await this.categoryApi.reorder(item.courseCategoryId, newOrder);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'จัดลำดับประเภทรายวิชาไม่สำเร็จ'));
    } finally {
      this.categories.reload();
    }
  }

  protected async deleteCategory(item: CourseCategory): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบประเภทรายวิชา',
      message: `ต้องการลบ ${item.nameTh} หรือไม่?\nหากมีรายวิชาอยู่ในประเภทนี้ ระบบจะไม่อนุญาตให้ลบ`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.categoryApi.remove(item.courseCategoryId);
      this.toast.success('ลบประเภทรายวิชาสำเร็จ');
      this.categories.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถลบประเภทที่มีรายวิชาใช้งานอยู่ได้'));
    }
  }

  protected async deleteCourse(item: Course): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบรายวิชา',
      message: `ต้องการลบ ${item.courseCode ?? ''} ${item.courseNameTh} หรือไม่?\nรายวิชาที่ถูกใช้งานในโครงสร้างหลักสูตรจะไม่สามารถลบได้`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.courseApi.remove(item.courseId);
      this.toast.success('ลบรายวิชาสำเร็จ');
      this.courses.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถลบรายวิชาที่ถูกใช้งานอยู่ได้'));
    }
  }

  protected editFromDetail(course: Course): void {
    this.detailOpen.set(false);
    void this.router.navigate(['/courses', course.courseId, 'edit'], {
      queryParams: this.formQuery(),
    });
  }
}
