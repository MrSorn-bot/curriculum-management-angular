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

import { AuthStore } from '../../core/auth/auth.store';
import { Course, CourseCodeRequest } from '../../core/models';
import { CourseApi, CourseCodeRequestApi } from '../../core/services/course.service';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import { formatThaiDate } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { CourseCodeRequestDialog } from './course-code-request-dialog';
import { courseLabel, normalizeSearch } from './course-search';

interface CurriculumUsageGroup {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear: number;
  majorNames: string[];
}

/** One row per course: curriculum usages come from the structure, requests are entered manually. */
interface CourseUsageRow {
  courseId: number;
  courseCode: string | null;
  courseNameTh: string | null;
  courseYear: number | null;
  curriculumGroups: CurriculumUsageGroup[];
  majorCount: number;
  requests: CourseCodeRequest[];
  searchCourse: string;
  searchUnits: string[];
}

@Component({
  selector: 'app-course-code-request-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, CourseCodeRequestDialog],
  templateUrl: './course-code-request-list.html',
})
export class CourseCodeRequestList {
  /** `?courseId=` narrows the page to one course. */
  readonly courseId = input<string>();

  private readonly requestApi = inject(CourseCodeRequestApi);
  private readonly courseApi = inject(CourseApi);
  private readonly majorApi = inject(MajorApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly formatDate = formatThaiDate;
  protected readonly contextCourseId = computed(() => toNumberOrNull(this.courseId()));

  protected readonly courseFilter = signal('');
  protected readonly unitFilter = signal('');
  private readonly courseTerm = debouncedSignal(this.courseFilter, 350);
  private readonly unitTerm = debouncedSignal(this.unitFilter, 350);

  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<CourseCodeRequest | null>(null);

  protected readonly lookups = resource({
    loader: async () => {
      const [courses, majors] = await Promise.all([
        fetchAllPages((pageIndex) =>
          this.courseApi.getAll({ courseType: 0, pageIndex, pageSize: 500 }),
        ),
        fetchAllPages((pageIndex) => this.majorApi.getAll({ pageIndex, pageSize: 200 })),
      ]);
      return { courses, majors };
    },
  });

  protected readonly data = resource({
    loader: async () => {
      const [requests, usages] = await Promise.all([
        fetchAllPages((pageIndex) => this.requestApi.getAll({ pageIndex, pageSize: 100 })),
        this.requestApi.getCurriculumUsages(),
      ]);
      return { requests, usages };
    },
  });

  protected readonly courses = computed<Course[]>(() => this.lookups.value()?.courses ?? []);
  protected readonly contextCourse = computed(
    () => this.courses().find((c) => c.courseId === this.contextCourseId()) ?? null,
  );
  protected readonly courseOptions = computed(() => this.courses().map(courseLabel));

  protected readonly unitOptions = computed(() => {
    const data = this.data.value();
    const values = [
      ...(data?.requests ?? []).map((r) => r.requesterUnit?.trim()),
      ...(data?.usages ?? []).map((u) => u.majorNameTh?.trim()),
    ].filter((v): v is string => !!v);
    return [...new Set(values)].sort((a, b) => a.localeCompare(b, 'th'));
  });

  protected readonly requesterUnitOptions = computed(() => {
    const majors = (this.lookups.value()?.majors ?? [])
      .map((m) => m.majorNameTh?.trim())
      .filter((v): v is string => !!v);
    return [...new Set([...this.unitOptions(), ...majors])].sort((a, b) =>
      a.localeCompare(b, 'th'),
    );
  });

  private readonly rows = computed<CourseUsageRow[]>(() => {
    const data = this.data.value();
    const rows = new Map<number, CourseUsageRow>();
    const rowFor = (
      id: number,
      code?: string | null,
      name?: string | null,
      year?: number | null,
    ) => {
      let row = rows.get(id);
      if (!row) {
        row = {
          courseId: id,
          courseCode: code ?? null,
          courseNameTh: name ?? null,
          courseYear: year ?? null,
          curriculumGroups: [],
          majorCount: 0,
          requests: [],
          searchCourse: '',
          searchUnits: [],
        };
        rows.set(id, row);
      }
      return row;
    };
    for (const u of data?.usages ?? []) {
      const row = rowFor(u.courseId, u.courseCode, u.courseNameTh, u.courseYear);
      let group = row.curriculumGroups.find((g) => g.curriculumId === u.curriculumId);
      if (!group) {
        group = {
          curriculumId: u.curriculumId,
          curriculumCode: u.curriculumCode,
          curriculumNameTh: u.curriculumNameTh,
          curriculumYear: u.curriculumYear,
          majorNames: [],
        };
        row.curriculumGroups.push(group);
      }
      if (!group.majorNames.includes(u.majorNameTh)) {
        group.majorNames.push(u.majorNameTh);
        row.majorCount += 1;
      }
    }
    for (const r of data?.requests ?? [])
      rowFor(r.courseId, r.courseCode, r.courseNameTh, r.courseYear).requests.push(r);
    for (const row of rows.values()) {
      row.searchCourse = normalizeSearch(
        [row.courseCode, row.courseNameTh, row.courseId].filter(Boolean).join(' '),
      );
      row.searchUnits = [
        ...row.curriculumGroups.flatMap((g) => [
          g.curriculumCode,
          g.curriculumNameTh,
          ...g.majorNames,
        ]),
        ...row.requests.map((r) => r.requesterUnit ?? ''),
      ].map(normalizeSearch);
    }
    return [...rows.values()].sort((a, b) =>
      (a.courseCode ?? '').localeCompare(b.courseCode ?? '', 'th'),
    );
  });

  protected readonly visibleRows = computed(() => {
    const courseKey = normalizeSearch(this.courseTerm());
    const unitKey = normalizeSearch(this.unitTerm());
    const contextId = this.contextCourseId();
    return this.rows().filter(
      (row) =>
        (contextId === null || row.courseId === contextId) &&
        (!courseKey || row.searchCourse.includes(courseKey)) &&
        (!unitKey || row.searchUnits.some((u) => u.includes(unitKey))),
    );
  });

  protected clearFilters(): void {
    this.courseFilter.set('');
    this.unitFilter.set('');
  }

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
      this.data.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ'));
    }
  }
}
