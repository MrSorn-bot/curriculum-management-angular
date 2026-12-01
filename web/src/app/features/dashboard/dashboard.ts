import { ChangeDetectionStrategy, Component, computed, inject, resource } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CourseApi, CourseCodeRequestApi } from '../../core/services/course.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { LecturerApi } from '../../core/services/lecturer.service';
import { MajorApi } from '../../core/services/major.service';
import { MajorMasterApi } from '../../core/services/master-data.service';
import {
  CurriculumTransferApi,
  ShortCourseTransferApi,
} from '../../core/services/transfer.service';
import {
  COURSE_TYPE_OPTIONS,
  DEGREE_LEVELS,
  courseReference,
  formatThaiDate,
  roleLabel,
} from '../../core/utils/labels';
import type { BarListItem } from '../../shared/ui/bar-list';
import { BarList } from '../../shared/ui/bar-list';
import type { PieChartItem } from '../../shared/ui/pie-chart';
import { PieChart } from '../../shared/ui/pie-chart';

const ONE_ROW = { pageIndex: 1, pageSize: 1 };
/** The API caps pageSize at 1000; grouped charts note when the data is larger than that. */
const ALL_ROWS = { pageIndex: 1, pageSize: 1000 };

const QUICK_ACTIONS = [
  {
    title: 'หลักสูตรและโครงสร้าง',
    description: 'จัดการหลักสูตร วิชาเอก หมวดวิชา กลุ่มวิชา และโครงสร้างรายวิชา',
    link: '/curriculums',
  },
  {
    title: 'รายวิชา',
    description: 'จัดการข้อมูลรายวิชา ประเภท และการนำรายวิชาไปใช้งาน',
    link: '/courses',
  },
  {
    title: 'ตรวจสอบข้อมูลซ้ำ',
    description: 'ตรวจสอบรหัส ชื่อ และข้อมูลที่มีความซ้ำหรือคล้ายคลึงกัน',
    link: '/similarity-check',
  },
  {
    title: 'เอกสารเทียบหลักสูตร',
    description: 'เลือกหลักสูตรเก่า–ใหม่และจัดเก็บเอกสารผลการเทียบ PDF',
    link: '/curriculum-transfers',
  },
  {
    title: 'คลังหน่วยกิตระยะสั้น',
    description: 'จัดการข้อมูลหลักสูตรระยะสั้นและการเทียบโอนหน่วยกิต',
    link: '/short-course-transfers',
  },
] as const;

function toPieItems(rows: { name: string; value: number }[]): PieChartItem[] {
  const total = rows.reduce((sum, row) => sum + row.value, 0);
  if (total === 0) return [];
  return rows
    .filter((row) => row.value > 0)
    .map((row) => ({ name: row.name, credits: row.value, percentage: (row.value / total) * 100 }));
}

@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, BarList, PieChart],
  templateUrl: './dashboard.html',
})
export class Dashboard {
  protected readonly auth = inject(AuthStore);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly majorMasterApi = inject(MajorMasterApi);
  private readonly courseApi = inject(CourseApi);
  private readonly courseCodeRequestApi = inject(CourseCodeRequestApi);
  private readonly lecturerApi = inject(LecturerApi);
  private readonly curriculumTransferApi = inject(CurriculumTransferApi);
  private readonly shortCourseTransferApi = inject(ShortCourseTransferApi);

  protected readonly quickActions = QUICK_ACTIONS;
  protected readonly roleText = computed(() => this.auth.roles().map(roleLabel).join(', ') || '-');

  /** Each count loads independently so one failing endpoint does not blank the whole summary. */
  protected readonly summary = resource({
    loader: async () => {
      const results = await Promise.allSettled([
        this.curriculumApi.getAll(ONE_ROW),
        this.majorApi.getAll(ONE_ROW),
        this.courseApi.getAll(ONE_ROW),
        this.lecturerApi.getAll(ONE_ROW),
      ]);
      const labels = ['หลักสูตร', 'วิชาเอก / สาขา', 'รายวิชา', 'อาจารย์'];
      return results.map((result, index) => {
        if (result.status === 'rejected')
          console.error('Dashboard count failed', labels[index], result.reason);
        return {
          label: labels[index],
          value: result.status === 'fulfilled' ? result.value.totalCount : null,
        };
      });
    },
  });

  protected readonly hasPartialError = computed(
    () => this.summary.value()?.some((card) => card.value === null) ?? false,
  );

  /** Course type counts come from the API's own totals, so they stay exact past 1000 courses. */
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
        this.courseApi.getAll(ALL_ROWS),
      ]);

      const byCategory = new Map<number, BarListItem>();
      for (const course of courses.data) {
        const row = byCategory.get(course.courseCategoryId);
        if (row) row.value += 1;
        else
          byCategory.set(course.courseCategoryId, {
            label: course.courseCategoryNameTh,
            hint: course.majorMasterNameTh,
            value: 1,
          });
      }

      return {
        byType: toPieItems(typeCounts),
        byCategory: [...byCategory.values()],
        truncated: courses.totalCount > courses.data.length,
        sampled: courses.data.length,
      };
    },
  });

  protected readonly curriculumStats = resource({
    loader: async () => {
      const [degreeCounts, majors, majorMasters] = await Promise.all([
        Promise.all(
          DEGREE_LEVELS.map(async (level) => ({
            label: level.label,
            value: (await this.curriculumApi.getAll({ ...ONE_ROW, degreeLevel: level.value }))
              .totalCount,
          })),
        ),
        this.majorApi.getAll(ALL_ROWS),
        this.majorMasterApi.getAll(ALL_ROWS),
      ]);

      const masterNames = new Map(majorMasters.data.map((m) => [m.majorMasterId, m.nameTh]));
      // A major master appears once per curriculum it is used in; count distinct curricula.
      const curriculaByMaster = new Map<number, Set<number>>();
      for (const major of majors.data) {
        const set = curriculaByMaster.get(major.majorMasterId) ?? new Set<number>();
        set.add(major.curriculumId);
        curriculaByMaster.set(major.majorMasterId, set);
      }

      const byMajor: BarListItem[] = [...curriculaByMaster.entries()].map(([id, curricula]) => ({
        label: masterNames.get(id) ?? `สาขา #${id}`,
        value: curricula.size,
      }));

      return {
        byDegree: degreeCounts,
        byMajor,
        truncated: majors.totalCount > majors.data.length,
      };
    },
  });

  protected readonly codeRequests = resource({
    loader: async () => {
      // The API's default order is newest request date first.
      const page = await this.courseCodeRequestApi.getAll({ pageIndex: 1, pageSize: 5 });
      return {
        total: page.totalCount,
        latest: page.data.map((request) => ({
          ...request,
          reference: courseReference(request.courseId, request.courseCode, 0),
          date: formatThaiDate(request.requestDate),
        })),
      };
    },
  });

  protected readonly transferStats = resource({
    loader: async () => {
      const [curriculumTransfers, shortTransfers, shortSources] = await Promise.all([
        this.curriculumTransferApi.getAll(ALL_ROWS),
        this.shortCourseTransferApi.getAll(ONE_ROW),
        this.shortCourseTransferApi.getSources(ONE_ROW),
      ]);
      const documents = curriculumTransfers.data;
      return {
        documentCount: curriculumTransfers.totalCount,
        coursePairCount: documents.reduce((sum, doc) => sum + doc.coursePairCount, 0),
        shortTransferCount: shortTransfers.totalCount,
        shortSourceCount: shortSources.totalCount,
        latest: [...documents]
          .sort((a, b) => b.curriculumTransferId - a.curriculumTransferId)
          .slice(0, 3),
        truncated: curriculumTransfers.totalCount > documents.length,
      };
    },
  });
}
