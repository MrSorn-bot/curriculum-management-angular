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
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { ComponentCourse, ComponentCourseQueryParams } from '../../core/models';
import { ComponentCourseApi, ComponentGroupApi } from '../../core/services/component-group.service';
import { CourseApi } from '../../core/services/course.service';
import { MajorMasterApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { courseReference, courseTypeLabel } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';

type SortBy = NonNullable<ComponentCourseQueryParams['sortBy']>;

@Component({
  selector: 'app-component-course-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, BackButton, Breadcrumb, Icon, StatusBadge],
  templateUrl: './component-course-list.html',
})
export class ComponentCourseList {
  readonly componentGroupId = input<string>();

  private readonly courseLinkApi = inject(ComponentCourseApi);
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly courseApi = inject(CourseApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly typeLabel = courseTypeLabel;
  protected readonly codeOf = (c: ComponentCourse) =>
    courseReference(c.courseId, c.courseCode, c.courseType);
  protected readonly toNumber = toNumberOrNull;

  protected readonly ctxGroupId = computed(() => toNumberOrNull(this.componentGroupId()));

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly filterGroupId = signal<number | null>(null);
  protected readonly filterMasterId = signal<number | null>(null);
  protected readonly filterCredit = signal<number | null>(null);
  protected readonly filterStatus = signal('');
  protected readonly filterYear = signal<number | null>(null);
  protected readonly sortBy = signal<SortBy>('courseCode');
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');

  protected readonly masters = resource({
    loader: async () => {
      const [groups, courses, majorMasters] = await Promise.all([
        this.groupApi.getAll({ pageIndex: 1, pageSize: 500 }),
        this.courseApi.getAll({ excludeShortCourses: true, pageIndex: 1, pageSize: 500 }),
        this.masterApi.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' }),
      ]);
      const years = [
        ...new Set(courses.data.map((c) => c.courseYear).filter((y): y is number => y !== null)),
      ];
      return {
        groups: groups.data,
        majorMasters: majorMasters.data,
        years: years.sort((a, b) => b - a),
      };
    },
  });

  protected readonly contextGroup = resource({
    params: () => this.ctxGroupId() ?? undefined,
    loader: ({ params }) => this.groupApi.getById(params),
  });

  /** Parent page for "ย้อนกลับ": the group's list once the group has loaded. */
  protected readonly backLink = computed(() => {
    const group = this.contextGroup.hasValue() ? this.contextGroup.value() : undefined;
    return group
      ? ['/majors', group.majorId, 'component-types', group.componentTypeId, 'groups']
      : ['/curriculums'];
  });

  protected readonly items = resource({
    params: () => ({
      componentGroupId: this.ctxGroupId() ?? this.filterGroupId(),
      majorMasterId: this.filterMasterId(),
      credit: this.filterCredit(),
      status: this.filterStatus() || null,
      courseYear: this.filterYear(),
      search: this.searchTerm().trim() || null,
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
    }),
    loader: async ({ params }) =>
      (await this.courseLinkApi.getAll({ ...params, pageIndex: 1, pageSize: 500 })).data,
  });

  protected readonly rows = computed(() => this.items.value() ?? []);
  protected readonly totalCredits = computed(() =>
    this.rows().reduce((sum, r) => sum + Number(r.credit || 0), 0),
  );
  protected readonly isFreeElective = computed(
    () => this.contextGroup.value()?.isFreeElective === true,
  );
  protected readonly createGroupId = computed(() => this.ctxGroupId() ?? this.filterGroupId());

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => {
    const g = this.contextGroup.value();
    if (!g) return [];
    return [
      { label: 'หลักสูตร', link: '/curriculums' },
      { label: 'สาขาวิชา', link: ['/curriculums', g.curriculumId, 'majors'] },
      {
        label: 'กลุ่มวิชา',
        link: ['/majors', g.majorId, 'component-types', g.componentTypeId, 'groups'],
      },
      { label: 'รายวิชาในกลุ่ม' },
    ];
  });

  protected groupLabel(id: number): string {
    const g = this.masters.value()?.groups.find((x) => x.componentGroupId === id);
    return g ? `${g.majorNameTh} / ${g.groupTypeNameTh}` : `#${id}`;
  }

  protected clearFilters(): void {
    this.search.set('');
    this.filterMasterId.set(null);
    this.filterCredit.set(null);
    this.filterStatus.set('');
    this.filterYear.set(null);
    this.sortBy.set('courseCode');
    this.sortDirection.set('asc');
    if (!this.ctxGroupId()) this.filterGroupId.set(null);
  }

  protected async remove(item: ComponentCourse): Promise<void> {
    const ok = await this.confirm.confirm({
      message: `ต้องการนำรายวิชา “${item.courseNameTh}” ออกจากโครงสร้างหรือไม่?`,
      confirmText: 'นำออก',
    });
    if (!ok) return;
    try {
      await this.courseLinkApi.remove(item.componentGroupId, item.courseId);
      this.toast.success('ลบรายวิชาออกจากโครงสร้างสำเร็จ');
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบรายการไม่สำเร็จ'));
    }
  }
}
