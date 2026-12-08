import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  resource,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CourseCodeRequest } from '../../core/models';
import { CourseApi, CourseCodeRequestApi } from '../../core/services/course.service';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import {
  courseReference,
  courseTypeLabel,
  totalCourseHours,
  usesSingleHours,
} from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CourseCodeRequestDialog } from './course-code-request-dialog';
import { groupUsagesByCurriculum, loadStateOf } from './course-usage';
import { CourseUsagePanels } from './course-usage-panels';

/** Where the page was opened from, set by the route's data; decides the back link. */
export type CourseDetailOrigin = 'courses' | 'course-code-requests';

/** Full-page course detail for staff, opened from the course list or the course code requests. */
@Component({
  selector: 'app-course-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, StatusBadge, CourseCodeRequestDialog, CourseUsagePanels],
  templateUrl: './course-detail.html',
})
export class CourseDetail {
  readonly courseId = input.required<string>();
  readonly origin = input<CourseDetailOrigin | undefined>(undefined);
  /** Query params of the course list, passed through so "back" and "edit" keep its selection. */
  readonly majorMasterId = input<string>();
  readonly courseCategoryId = input<string>();

  private readonly courseApi = inject(CourseApi);
  private readonly requestApi = inject(CourseCodeRequestApi);
  private readonly majorApi = inject(MajorApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly typeLabel = courseTypeLabel;
  protected readonly singleHours = usesSingleHours;
  protected readonly id = computed(() => toNumberOrNull(this.courseId()) ?? 0);

  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<CourseCodeRequest | null>(null);

  protected readonly course = resource({
    params: () => this.id(),
    loader: ({ params }) => this.courseApi.getById(params),
  });

  /** value() throws while a resource is in error, so every read below checks hasValue() first. */
  private readonly loadedCourse = computed(() =>
    this.course.hasValue() ? this.course.value() : undefined,
  );

  /**
   * Course code requests apply to regular courses and internships, not short courses, so the
   * usage data waits for the course type and is not loaded at all for a short course.
   */
  private readonly usageCourseId = computed(() => {
    const c = this.loadedCourse();
    return c && c.courseType !== 1 ? c.courseId : undefined;
  });

  protected readonly usages = resource({
    params: () => this.usageCourseId(),
    loader: ({ params }) => this.requestApi.getCurriculumUsages(params),
  });

  protected readonly requests = resource({
    params: () => this.usageCourseId(),
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        this.requestApi.getAll({ courseId: params, pageIndex, pageSize: 100 }),
      ),
  });

  /**
   * Only feeds the requester-unit suggestions of the staff dialog, so it is not loaded for
   * other users or for a course without the dialog, and a failure just leaves fewer options.
   */
  private readonly majors = resource({
    params: () => (this.auth.isStaff() && this.usageCourseId() ? true : undefined),
    loader: () => fetchAllPages((pageIndex) => this.majorApi.getAll({ pageIndex, pageSize: 200 })),
  });

  protected readonly code = computed(() => {
    const c = this.loadedCourse();
    return c ? courseReference(c.courseId, c.courseCode, c.courseType) : '';
  });
  protected readonly totalHours = computed(() => {
    const c = this.loadedCourse();
    return c ? totalCourseHours(c) : 0;
  });
  protected readonly usageList = computed(() =>
    this.usages.hasValue() ? this.usages.value() : [],
  );
  protected readonly requestList = computed(() =>
    this.requests.hasValue() ? this.requests.value() : [],
  );
  protected readonly curriculumGroups = computed(() => groupUsagesByCurriculum(this.usageList()));
  protected readonly usagesState = computed(() => loadStateOf(this.usages));
  protected readonly requestsState = computed(() => loadStateOf(this.requests));
  protected readonly dialogCourses = computed(() => {
    const c = this.loadedCourse();
    return c ? [c] : [];
  });
  protected readonly unitOptions = computed(() => {
    const values = [
      ...(this.majors.hasValue() ? this.majors.value() : []).map((m) => m.majorNameTh?.trim()),
      ...this.requestList().map((r) => r.requesterUnit?.trim()),
    ].filter((v): v is string => !!v);
    return [...new Set(values)].sort((a, b) => a.localeCompare(b, 'th'));
  });

  protected readonly listQuery = computed(() => ({
    majorMasterId: toNumberOrNull(this.majorMasterId()) ?? undefined,
    courseCategoryId: toNumberOrNull(this.courseCategoryId()) ?? undefined,
  }));
  protected readonly back = computed(() =>
    this.origin() === 'courses'
      ? { link: '/courses', label: 'กลับไปหน้ารายวิชา', query: this.listQuery() }
      : { link: '/course-code-requests', label: 'กลับไปหน้าการขอรหัสวิชา', query: {} },
  );

  protected openCreate(): void {
    this.editing.set(null);
    this.dialogOpen.set(true);
  }

  protected openEdit(item: CourseCodeRequest): void {
    this.editing.set(item);
    this.dialogOpen.set(true);
  }

  protected async remove(item: CourseCodeRequest): Promise<void> {
    if (!(await this.confirm.confirm({ message: 'ต้องการลบรายการนี้หรือไม่?', confirmText: 'ลบ' })))
      return;
    try {
      await this.requestApi.remove(item.courseCodeRequestId);
      this.toast.success('ลบรายการแล้ว');
      this.requests.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ'));
    }
  }
}
