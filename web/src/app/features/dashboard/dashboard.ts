import { ChangeDetectionStrategy, Component, computed, inject, resource } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CourseApi } from '../../core/services/course.service';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { LecturerApi } from '../../core/services/lecturer.service';
import { MajorApi } from '../../core/services/major.service';
import { roleLabel } from '../../core/utils/labels';

const ONE_ROW = { pageIndex: 1, pageSize: 1 };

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

@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  templateUrl: './dashboard.html',
})
export class Dashboard {
  protected readonly auth = inject(AuthStore);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorApi = inject(MajorApi);
  private readonly courseApi = inject(CourseApi);
  private readonly lecturerApi = inject(LecturerApi);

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
}
