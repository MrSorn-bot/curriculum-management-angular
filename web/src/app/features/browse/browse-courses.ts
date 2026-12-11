import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { Course } from '../../core/models';
import { CourseApi } from '../../core/services/course.service';
import { CourseCategoryApi, MajorMasterApi } from '../../core/services/master-data.service';
import { fetchAllPages } from '../../core/utils/files';
import { courseReference, creditNotation, totalCourseHours } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { focusOnViewChange } from '../../shared/ui/focus-on-view-change';
import { Pagination } from '../../shared/ui/pagination';
import { StatusBadge } from '../../shared/ui/status-badge';

const PAGE_SIZE = 20;

/**
 * withComponentInputBinding sets every input the route does not provide to undefined, which would
 * wipe out the default when this component is the routed /browse/courses page.
 */
const orDefault = (fallback: string) => (value: string | undefined) => value ?? fallback;

/**
 * Read-only course browser: pick a major master, then a category, then browse courses.
 * Reused for short courses (courseType 1) by BrowseShortCourses.
 */
@Component({
  selector: 'app-browse-courses',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Breadcrumb, Pagination, StatusBadge],
  templateUrl: './browse-courses.html',
})
export class BrowseCourses {
  readonly courseType = input<0 | 1>(0);
  readonly heading = input('รายวิชา', { transform: orDefault('รายวิชา') });
  readonly description = input('ค้นหาและดูรายละเอียดรายวิชาในระบบ', {
    transform: orDefault('ค้นหาและดูรายละเอียดรายวิชาในระบบ'),
  });
  readonly detailBase = input('/browse/courses', { transform: orDefault('/browse/courses') });
  /** Query params. */
  readonly search = input<string>();
  readonly majorMasterId = input<string>();
  readonly courseCategoryId = input<string>();
  readonly yearParam = input<string | undefined>(undefined, { alias: 'year' });
  readonly statusParam = input<string | undefined>(undefined, { alias: 'status' });

  private readonly router = inject(Router);
  private readonly courseApi = inject(CourseApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly categoryApi = inject(CourseCategoryApi);

  protected readonly credits = creditNotation;
  protected readonly hours = totalCourseHours;
  protected readonly codeOf = (c: Course) =>
    courseReference(c.courseId, c.courseCode, c.courseType);
  protected readonly toNumber = toNumberOrNull;

  protected readonly masterId = computed(() => toNumberOrNull(this.majorMasterId()));
  protected readonly categoryId = computed(() => toNumberOrNull(this.courseCategoryId()));

  protected readonly keyword = linkedSignal(() => this.search() ?? '');
  private readonly keywordTerm = debouncedSignal(this.keyword);
  protected readonly masterSearch = signal('');
  protected readonly status = linkedSignal((): string => {
    const status = this.statusParam();
    return status === 'ACTIVE' || status === 'INACTIVE' ? status : '';
  });
  protected readonly year = linkedSignal(() => toNumberOrNull(this.yearParam()));
  protected readonly page = signal(1);

  protected readonly masters = resource({
    loader: () =>
      fetchAllPages((pageIndex) =>
        this.masterApi.getAll({ pageIndex, pageSize: 100, status: 'ACTIVE' }),
      ),
  });

  protected readonly categories = resource({
    params: () => this.masterId() ?? undefined,
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        this.categoryApi.getAll({
          majorMasterId: params,
          pageIndex,
          pageSize: 100,
          status: 'ACTIVE',
        }),
      ),
  });

  protected readonly master = computed(
    () => this.masters.value()?.find((m) => m.majorMasterId === this.masterId()) ?? null,
  );
  protected readonly category = computed(
    () => this.categories.value()?.find((c) => c.courseCategoryId === this.categoryId()) ?? null,
  );
  /** A search typed on the home page shows matches across every category straight away. */
  protected readonly showCourses = computed(() => !!this.category() || !!this.keywordTerm().trim());

  protected readonly filteredMasters = computed(() => {
    const k = this.masterSearch().trim().toLocaleLowerCase('th-TH');
    const list = this.masters.value() ?? [];
    return k
      ? list.filter((m) =>
          [m.nameTh, m.nameEn ?? ''].some((v) => v.toLocaleLowerCase('th-TH').includes(k)),
        )
      : list;
  });

  protected readonly courses = resource({
    params: () =>
      this.showCourses()
        ? {
            search: this.keywordTerm().trim() || null,
            majorMasterId: this.masterId(),
            courseCategoryId: this.category() ? this.categoryId() : null,
            status: this.status() || null,
            courseYear: this.year(),
            courseType: this.courseType() === 1 ? (1 as const) : null,
            excludeShortCourses: this.courseType() !== 1,
            pageIndex: this.page(),
          }
        : undefined,
    loader: ({ params }) => this.courseApi.getAll({ ...params, pageSize: PAGE_SIZE }),
  });

  protected readonly breadcrumb = computed(() => [
    { label: 'หน้าหลัก', link: '/browse' },
    { label: this.heading() },
  ]);

  constructor() {
    focusOnViewChange(() => {
      if (this.showCourses()) return 'brc-results';
      return this.master() ? 'brc-step2' : 'brc-step1';
    });

    // The filters live in the URL (replaced, not pushed) so "ย้อนกลับ" from a course brings the
    // list back as it was.
    effect(() => {
      const keyword = this.keywordTerm();
      // Wait for the debounce to settle: before that the URL would drop a search the box still shows.
      if (keyword !== this.keyword()) return;
      void this.router.navigate([], {
        queryParams: this.filterParams(keyword),
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    });
  }

  /** The filter query params; an empty filter is left out of the URL. */
  private filterParams(keyword: string) {
    return {
      search: keyword.trim() ? keyword : undefined,
      year: this.year() ?? undefined,
      status: this.status() || undefined,
    };
  }

  protected goTo(majorMasterId: number | null, courseCategoryId: number | null = null): void {
    this.page.set(1);
    void this.router.navigate([], {
      queryParams: {
        ...this.filterParams(this.keyword().trim()),
        majorMasterId: majorMasterId ?? undefined,
        courseCategoryId: courseCategoryId ?? undefined,
      },
      replaceUrl: true,
    });
  }

  protected setFilter<T>(target: { set(value: T): void }, value: T): void {
    target.set(value);
    this.page.set(1);
  }
}
