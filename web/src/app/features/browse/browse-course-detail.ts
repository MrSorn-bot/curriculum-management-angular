import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  resource,
} from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CourseApi } from '../../core/services/course.service';
import { ShortCourseTransferApi } from '../../core/services/transfer.service';
import { fetchAllPages } from '../../core/utils/files';
import { courseReference, totalCourseHours, usesSingleHours } from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { StatusBadge } from '../../shared/ui/status-badge';
import { courseUsageData } from '../course/course-usage';
import { CourseUsagePanels } from '../course/course-usage-panels';

/** Course detail for the browse site; with `shortCourse` it also lists credit transfers. */
@Component({
  selector: 'app-browse-course-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, BackButton, Breadcrumb, StatusBadge, CourseUsagePanels],
  templateUrl: './browse-course-detail.html',
})
export class BrowseCourseDetail {
  readonly id = input.required<string>();
  /** On the routed /browse/courses/:id page withComponentInputBinding sets this to undefined. */
  readonly shortCourse = input(false, {
    transform: (value: boolean | undefined) => value ?? false,
  });
  /** Set when arriving from a curriculum page so "back" returns there. */
  readonly fromCurriculumId = input<string>();
  readonly fromMajorId = input<string>();

  private readonly courseApi = inject(CourseApi);
  private readonly transferApi = inject(ShortCourseTransferApi);
  protected readonly auth = inject(AuthStore);

  protected readonly singleHours = usesSingleHours;

  /**
   * Course code requests apply to regular courses and internships, so short courses skip these.
   * The API gives them only to signed-in users, so visitors do not ask for them either.
   */
  private readonly usageCourseId = computed(() =>
    this.shortCourse() || !this.auth.isLoggedIn()
      ? undefined
      : (toNumberOrNull(this.id()) ?? undefined),
  );
  protected readonly usage = courseUsageData(() => this.usageCourseId());

  protected readonly data = resource({
    params: () => ({ id: toNumberOrNull(this.id()) ?? 0, shortCourse: this.shortCourse() }),
    loader: async ({ params }) => {
      if (!params.id) throw new Error('รหัสข้อมูลไม่ถูกต้อง');
      const course = await this.courseApi.getById(params.id);
      if ((course.courseType === 1) !== params.shortCourse) throw new Error('ไม่พบข้อมูลในหมวดนี้');
      const transfers = params.shortCourse
        ? await fetchAllPages((pageIndex) =>
            this.transferApi.getAll({ sourceCourseId: params.id, pageIndex, pageSize: 100 }),
          )
        : [];
      return { course, transfers };
    },
  });

  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly loaded = computed(() =>
    this.data.hasValue() ? this.data.value() : undefined,
  );
  protected readonly course = computed(() => this.loaded()?.course ?? null);
  protected readonly errorMessage = computed(() => {
    const error = this.data.error();
    if (!error) return '';
    return error instanceof Error && error.message ? error.message : 'ไม่สามารถโหลดรายละเอียดได้';
  });
  protected readonly code = computed(() => {
    const c = this.course();
    return c ? courseReference(c.courseId, c.courseCode, c.courseType) : '';
  });
  protected readonly totalHours = computed(() => {
    const c = this.course();
    return c ? totalCourseHours(c) : 0;
  });

  protected readonly listLink = computed(() =>
    this.shortCourse() ? '/browse/short-courses' : '/browse/courses',
  );
  protected readonly listLabel = computed(() => (this.shortCourse() ? 'หลักสูตรระยะสั้น' : 'รายวิชา'));
  /** Where "ย้อนกลับ" goes when the page was opened directly: the curriculum it came from, or the list. */
  protected readonly back = computed(() => {
    const curriculumId = this.shortCourse() ? null : toNumberOrNull(this.fromCurriculumId());
    if (!curriculumId) return { link: [this.listLink()], query: {} };
    const majorId = toNumberOrNull(this.fromMajorId());
    return {
      link: ['/browse/curriculums', curriculumId],
      query: majorId ? { majorId } : {},
    };
  });

  protected readonly breadcrumb = computed(() => [
    { label: 'หน้าหลัก', link: '/browse' },
    { label: this.listLabel(), link: this.listLink() },
    { label: this.course()?.courseNameTh ?? 'รายละเอียด' },
  ]);
}
