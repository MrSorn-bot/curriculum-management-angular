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
  creditNotation,
  formatThaiDate,
} from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CourseCodeRequestDialog } from './course-code-request-dialog';
import { groupUsagesByCurriculum } from './course-usage';

@Component({
  selector: 'app-course-code-request-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, StatusBadge, CourseCodeRequestDialog],
  templateUrl: './course-code-request-detail.html',
})
export class CourseCodeRequestDetail {
  readonly courseId = input.required<string>();

  private readonly courseApi = inject(CourseApi);
  private readonly requestApi = inject(CourseCodeRequestApi);
  private readonly majorApi = inject(MajorApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly formatDate = formatThaiDate;
  protected readonly typeLabel = courseTypeLabel;
  protected readonly credits = creditNotation;
  protected readonly id = computed(() => toNumberOrNull(this.courseId()) ?? 0);

  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<CourseCodeRequest | null>(null);

  protected readonly course = resource({
    params: () => this.id(),
    loader: ({ params }) => this.courseApi.getById(params),
  });

  protected readonly usages = resource({
    params: () => this.id(),
    loader: ({ params }) => this.requestApi.getCurriculumUsages(params),
  });

  protected readonly requests = resource({
    params: () => this.id(),
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        this.requestApi.getAll({ courseId: params, pageIndex, pageSize: 100 }),
      ),
  });

  /**
   * Only feeds the requester-unit suggestions of the staff dialog, so it is not loaded for
   * other users, and a failure just leaves fewer options.
   */
  private readonly majors = resource({
    params: () => (this.auth.isStaff() ? true : undefined),
    loader: () => fetchAllPages((pageIndex) => this.majorApi.getAll({ pageIndex, pageSize: 200 })),
  });

  /** value() throws while a resource is in error, so every read below checks hasValue() first. */
  private readonly loadedCourse = computed(() =>
    this.course.hasValue() ? this.course.value() : undefined,
  );
  protected readonly code = computed(() => {
    const c = this.loadedCourse();
    return c ? courseReference(c.courseId, c.courseCode, c.courseType) : '';
  });
  protected readonly usageList = computed(() =>
    this.usages.hasValue() ? this.usages.value() : [],
  );
  protected readonly curriculumGroups = computed(() => groupUsagesByCurriculum(this.usageList()));
  protected readonly dialogCourses = computed(() => {
    const c = this.loadedCourse();
    return c ? [c] : [];
  });
  protected readonly unitOptions = computed(() => {
    const values = [
      ...(this.majors.hasValue() ? this.majors.value() : []).map((m) => m.majorNameTh?.trim()),
      ...(this.requests.hasValue() ? this.requests.value() : []).map((r) =>
        r.requesterUnit?.trim(),
      ),
    ].filter((v): v is string => !!v);
    return [...new Set(values)].sort((a, b) => a.localeCompare(b, 'th'));
  });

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
