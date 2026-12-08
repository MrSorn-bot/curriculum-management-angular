import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import type { Curriculum, LecturerMajorRole } from '../../core/models';
import { CourseApi } from '../../core/services/course.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { LecturerApi } from '../../core/services/lecturer.service';
import { MajorApi } from '../../core/services/major.service';
import {
  CurriculumTransferApi,
  ShortCourseTransferApi,
} from '../../core/services/transfer.service';
import {
  countCoursesByCategory,
  tally,
  toCountItems,
  toPieItems,
} from '../../core/utils/chart-data';
import { fetchAllPages } from '../../core/utils/files';
import { COURSE_TYPE_OPTIONS, DEGREE_LEVELS } from '../../core/utils/labels';
import { toNumberOrNull } from '../../core/utils/signals';
import { BarList } from '../../shared/ui/bar-list';
import { PieChart } from '../../shared/ui/pie-chart';

/** The browse site only shows ACTIVE records, so every figure here counts ACTIVE only. */
const ACTIVE = 'ACTIVE';
const ONE_ROW = { pageIndex: 1, pageSize: 1, status: ACTIVE };
const PAGE_SIZE = 200;

interface MajorLecturers {
  majorId: number;
  majorNameTh: string;
  curriculumId: number;
  curriculumCode: string;
  /** lecturerId → that lecturer's rank and every role they hold in this major. */
  lecturers: Map<number, { academicRank: string | null; roles: Set<string> }>;
}

/** The ids in a list, or null when it failed to load so the caller can skip that filter. */
async function idsOrNull<T>(
  rows: Promise<T[]>,
  idOf: (row: T) => number,
): Promise<Set<number> | null> {
  try {
    return new Set((await rows).map(idOf));
  } catch (error) {
    console.warn(
      'Could not load an ACTIVE list for the lecturer section; showing it unfiltered.',
      error,
    );
    return null;
  }
}

function groupRolesByMajor(roles: readonly LecturerMajorRole[]): MajorLecturers[] {
  const majors = new Map<number, MajorLecturers>();
  for (const role of roles) {
    if (role.lecturerStatus && role.lecturerStatus !== ACTIVE) continue;
    let major = majors.get(role.majorId);
    if (!major) {
      major = {
        majorId: role.majorId,
        majorNameTh: role.majorNameTh,
        curriculumId: role.curriculumId,
        curriculumCode: role.curriculumCode,
        lecturers: new Map(),
      };
      majors.set(role.majorId, major);
    }
    // A lecturer can hold several roles in one major but is still one person there.
    const lecturer = major.lecturers.get(role.lecturerId);
    if (lecturer) lecturer.roles.add(role.roleType);
    else
      major.lecturers.set(role.lecturerId, {
        academicRank: role.academicRank,
        roles: new Set([role.roleType]),
      });
  }
  return [...majors.values()].sort(
    (a, b) =>
      a.majorNameTh.localeCompare(b.majorNameTh, 'th') ||
      a.curriculumCode.localeCompare(b.curriculumCode, 'th'),
  );
}

@Component({
  selector: 'app-browse-overview',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, BarList, PieChart],
  templateUrl: './browse-overview.html',
})
export class BrowseOverview {
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly courseApi = inject(CourseApi);
  private readonly lecturerApi = inject(LecturerApi);
  private readonly curriculumTransferApi = inject(CurriculumTransferApi);
  private readonly shortCourseTransferApi = inject(ShortCourseTransferApi);

  /** Each count loads on its own so one failing endpoint only blanks its own card. */
  protected readonly counts = resource({
    loader: async () => {
      const cards = [
        { label: 'หลักสูตร', load: () => this.curriculumApi.getAll(ONE_ROW) },
        { label: 'วิชาเอก', load: () => this.majorApi.getAll(ONE_ROW) },
        {
          label: 'รายวิชา',
          load: () => this.courseApi.getAll({ ...ONE_ROW, excludeShortCourses: true }),
        },
        {
          label: 'หลักสูตรระยะสั้น',
          load: () => this.courseApi.getAll({ ...ONE_ROW, courseType: 1 }),
        },
        { label: 'อาจารย์', load: () => this.lecturerApi.getAll(ONE_ROW) },
      ];
      const results = await Promise.allSettled(cards.map((card) => card.load()));
      return results.map((result, index) => {
        if (result.status === 'rejected')
          console.error('Browse overview count failed', cards[index].label, result.reason);
        return {
          label: cards[index].label,
          value: result.status === 'fulfilled' ? result.value.totalCount : null,
        };
      });
    },
  });

  protected readonly hasCountError = computed(
    () => this.counts.value()?.some((card) => card.value === null) ?? false,
  );

  protected readonly curriculums = resource({
    loader: async () => {
      const [curriculums, majors] = await Promise.all([
        fetchAllPages((pageIndex) =>
          this.curriculumApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
        ),
        fetchAllPages((pageIndex) =>
          this.majorApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
        ),
      ]);

      const majorCount = new Map<number, number>();
      for (const major of majors) {
        majorCount.set(major.curriculumId, (majorCount.get(major.curriculumId) ?? 0) + 1);
      }
      const byNewest = (a: Curriculum, b: Curriculum) =>
        b.curriculumYear - a.curriculumYear ||
        a.curriculumCode.localeCompare(b.curriculumCode, 'th');

      return DEGREE_LEVELS.map((level) => ({
        level: level.value,
        label: level.label,
        items: curriculums
          .filter((c) => c.degreeLevel === level.value)
          .sort(byNewest)
          .map((c) => ({ ...c, majorCount: majorCount.get(c.curriculumId) ?? 0 })),
      })).filter((group) => group.items.length > 0);
    },
  });

  protected readonly courseStats = resource({
    loader: async () => {
      const [typeCounts, courses] = await Promise.all([
        Promise.all(
          COURSE_TYPE_OPTIONS.map(async (option) => ({
            name: option.label,
            value: (await this.courseApi.getAll({ ...ONE_ROW, courseType: option.value }))
              .totalCount,
          })),
        ),
        fetchAllPages((pageIndex) =>
          this.courseApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
        ),
      ]);
      return { byType: toPieItems(typeCounts), byCategory: countCoursesByCategory(courses) };
    },
  });

  protected readonly comparisons = resource({
    loader: async () => {
      const [documents, shortSources] = await Promise.all([
        fetchAllPages((pageIndex) =>
          this.curriculumTransferApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
        ),
        this.shortCourseTransferApi.getSources(ONE_ROW),
      ]);
      return {
        documentCount: documents.length,
        shortSourceCount: shortSources.totalCount,
        latest: [...documents]
          .sort((a, b) => b.curriculumTransferId - a.curriculumTransferId)
          .slice(0, 3),
      };
    },
  });

  protected readonly lecturerRoles = resource({
    loader: async () => {
      const [roles, curriculums, majors] = await Promise.all([
        fetchAllPages((pageIndex) => this.lecturerApi.getRoles({ pageIndex, pageSize: PAGE_SIZE })),
        // Roles carry only the lecturer's status, so drop those whose curriculum or major is no
        // longer ACTIVE. If one of these lists fails, skip that filter rather than lose the section.
        idsOrNull(
          fetchAllPages((pageIndex) =>
            this.curriculumApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
          ),
          (curriculum) => curriculum.curriculumId,
        ),
        idsOrNull(
          fetchAllPages((pageIndex) =>
            this.majorApi.getAll({ pageIndex, pageSize: PAGE_SIZE, status: ACTIVE }),
          ),
          (major) => major.majorId,
        ),
      ]);
      return groupRolesByMajor(
        roles.filter(
          (role) =>
            (!curriculums || curriculums.has(role.curriculumId)) &&
            (!majors || majors.has(role.majorId)),
        ),
      );
    },
  });

  /** null = every major. */
  protected readonly selectedMajorId = signal<number | null>(null);

  protected readonly majorOptions = computed(() =>
    (this.lecturerRoles.value() ?? []).map((major) => ({
      majorId: major.majorId,
      label: `${major.majorNameTh} · ${major.curriculumCode}`,
    })),
  );

  protected readonly selectedMajor = computed(() => {
    const id = this.selectedMajorId();
    return id === null
      ? null
      : ((this.lecturerRoles.value() ?? []).find((major) => major.majorId === id) ?? null);
  });

  protected readonly lecturersPerMajor = computed(() =>
    (this.lecturerRoles.value() ?? []).map((major) => ({
      label: major.majorNameTh,
      hint: major.curriculumCode,
      value: major.lecturers.size,
    })),
  );

  protected readonly totalLecturers = computed(
    () =>
      new Set((this.lecturerRoles.value() ?? []).flatMap((major) => [...major.lecturers.keys()]))
        .size,
  );

  protected readonly selectedBreakdown = computed(() => {
    const major = this.selectedMajor();
    if (!major) return null;
    const byRole = new Map<string, number>();
    const byRank = new Map<string, number>();
    for (const lecturer of major.lecturers.values()) {
      for (const role of lecturer.roles) tally(byRole, role);
      tally(byRank, lecturer.academicRank || 'ไม่ระบุ');
    }
    return {
      count: major.lecturers.size,
      byRole: toCountItems(byRole),
      byRank: toCountItems(byRank),
      queryParams: { curriculumId: major.curriculumId, majorId: major.majorId },
    };
  });

  protected selectMajor(value: unknown): void {
    this.selectedMajorId.set(toNumberOrNull(value));
  }
}
