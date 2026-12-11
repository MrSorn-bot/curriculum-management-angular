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
import { Router } from '@angular/router';

import { Course } from '../../core/models';
import { NavigationHistory } from '../../core/navigation/navigation-history';
import { ComponentCourseApi, ComponentGroupApi } from '../../core/services/component-group.service';
import { CourseApi } from '../../core/services/course.service';
import { MajorMasterApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { courseReference } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { StatusBadge } from '../../shared/ui/status-badge';

@Component({
  selector: 'app-component-course-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, BackButton, StatusBadge],
  templateUrl: './component-course-form.html',
})
export class ComponentCourseForm {
  /** Route param or `?componentGroupId=`. */
  readonly componentGroupId = input<string>();

  private readonly router = inject(Router);
  private readonly history = inject(NavigationHistory);
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly courseLinkApi = inject(ComponentCourseApi);
  private readonly courseApi = inject(CourseApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly toast = inject(ToastService);

  protected readonly codeOf = (c: Course) =>
    courseReference(c.courseId, c.courseCode, c.courseType);
  protected readonly toNumber = toNumberOrNull;
  protected readonly groupId = computed(() => toNumberOrNull(this.componentGroupId()) ?? 0);

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search, 300);
  protected readonly masterId = signal<number | null>(null);
  protected readonly credit = signal<number | null>(null);
  protected readonly year = signal<number | null>(null);
  protected readonly status = signal('');
  protected readonly onlyAvailable = signal(true);
  protected readonly selectedIds = signal<ReadonlySet<number>>(new Set());
  protected readonly saving = signal(false);

  protected readonly data = resource({
    params: () => this.groupId(),
    loader: async ({ params: groupId }) => {
      if (!groupId) throw new Error('ไม่พบกลุ่มวิชาที่ต้องการ');
      const [group, courses, masters, existing] = await Promise.all([
        this.groupApi.getById(groupId),
        this.courseApi.getAll({ excludeShortCourses: true, pageIndex: 1, pageSize: 1000 }),
        this.masterApi.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' }),
        this.courseLinkApi.getAll({ componentGroupId: groupId, pageIndex: 1, pageSize: 500 }),
      ]);
      return { group, courses: courses.data, masters: masters.data, existing: existing.data };
    },
  });

  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly loaded = computed(() =>
    this.data.hasValue() ? this.data.value() : undefined,
  );
  protected readonly group = computed(() => this.loaded()?.group ?? null);
  private readonly existingIds = computed(
    () => new Set(this.loaded()?.existing.map((e) => e.courseId) ?? []),
  );
  protected readonly years = computed(() =>
    [
      ...new Set(
        (this.loaded()?.courses ?? [])
          .map((c) => c.courseYear)
          .filter((y): y is number => y !== null),
      ),
    ].sort((a, b) => b - a),
  );

  protected readonly visibleCourses = computed(() => {
    const keyword = this.searchTerm().trim().toLocaleLowerCase('th-TH');
    const existing = this.existingIds();
    const selected = this.selectedIds();
    return (this.loaded()?.courses ?? [])
      .filter((c) => {
        const text =
          `${c.courseCode ?? ''} ${c.courseNameTh} ${c.courseNameEn ?? ''}`.toLocaleLowerCase(
            'th-TH',
          );
        return (
          c.courseType !== 1 &&
          (!keyword || text.includes(keyword)) &&
          (this.masterId() === null || c.majorMasterId === this.masterId()) &&
          (this.credit() === null || c.credit === this.credit()) &&
          (this.year() === null || c.courseYear === this.year()) &&
          (!this.status() || c.status === this.status()) &&
          (!this.onlyAvailable() || !existing.has(c.courseId))
        );
      })
      .map((c) => ({ ...c, added: existing.has(c.courseId), selected: selected.has(c.courseId) }));
  });

  private readonly courseById = computed(
    () => new Map((this.loaded()?.courses ?? []).map((c) => [c.courseId, c])),
  );
  protected readonly selectedCredits = computed(() =>
    [...this.selectedIds()].reduce(
      (sum, id) => sum + Number(this.courseById().get(id)?.credit ?? 0),
      0,
    ),
  );
  protected readonly currentCredits = computed(() =>
    (this.loaded()?.existing ?? []).reduce((sum, e) => sum + Number(e.credit ?? 0), 0),
  );
  protected readonly totalCredits = computed(() => this.currentCredits() + this.selectedCredits());
  protected readonly missingCredits = computed(() =>
    Math.max(Number(this.group()?.minCredits ?? 0) - this.totalCredits(), 0),
  );
  protected readonly backLink = computed(() =>
    this.groupId() ? ['/component-groups', this.groupId(), 'courses'] : ['/component-courses'],
  );

  /** Cancel and after-save: back to the page the form was opened from. */
  protected async back(): Promise<void> {
    await this.history.back(this.router.createUrlTree(this.backLink()));
  }

  protected toggle(courseId: number, checked: boolean): void {
    if (this.existingIds().has(courseId)) return;
    this.selectedIds.update((current) => {
      const next = new Set(current);
      if (checked) next.add(courseId);
      else next.delete(courseId);
      return next;
    });
  }

  protected selectAllVisible(): void {
    this.selectedIds.update((current) => {
      const next = new Set(current);
      for (const c of this.visibleCourses()) if (!c.added) next.add(c.courseId);
      return next;
    });
  }

  protected clearSelection(): void {
    this.selectedIds.set(new Set());
  }

  protected clearFilters(): void {
    this.search.set('');
    this.masterId.set(null);
    this.credit.set(null);
    this.year.set(null);
    this.status.set('');
    this.onlyAvailable.set(true);
  }

  protected async save(): Promise<void> {
    const ids = [...this.selectedIds()];
    if (!ids.length) {
      this.toast.error('กรุณาเลือกรายวิชาอย่างน้อย 1 รายการ');
      return;
    }
    this.saving.set(true);
    let added = 0;
    const failures: string[] = [];
    try {
      for (const courseId of ids) {
        try {
          await this.courseLinkApi.create({ componentGroupId: this.groupId(), courseId });
          added += 1;
        } catch (error) {
          const course = this.courseById().get(courseId);
          failures.push(
            `${course?.courseNameTh ?? courseId}: ${getApiErrorMessage(error, 'เพิ่มไม่สำเร็จ')}`,
          );
        }
      }
      if (failures.length) {
        this.toast.error(`เพิ่มได้ ${added} รายการ · ไม่สำเร็จ: ${failures.join(' / ')}`);
        this.selectedIds.set(new Set());
        this.data.reload();
        return;
      }
      this.toast.success(`เพิ่มรายวิชาเข้าสู่กลุ่มสำเร็จ ${added} รายการ`);
      await this.back();
    } finally {
      this.saving.set(false);
    }
  }
}
