import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { Icon, IconName } from '../../shared/ui/icon';

import { BrowseOverview } from './browse-overview';

interface Section {
  title: string;
  description: string;
  icon: IconName;
  link: string;
}

const SECTIONS: Section[] = [
  {
    title: 'หลักสูตร',
    description: 'รายละเอียดหลักสูตร สาขาวิชา และโครงสร้างการเรียน',
    icon: 'graduation',
    link: '/browse/curriculums',
  },
  {
    title: 'รายวิชา',
    description: 'ค้นหารายวิชาตามสาขาและประเภทรายวิชา',
    icon: 'book',
    link: '/browse/courses',
  },
  {
    title: 'หลักสูตรระยะสั้น',
    description: 'ดูหลักสูตร รายละเอียดรายวิชา และข้อมูลเทียบหน่วยกิต',
    icon: 'layers',
    link: '/browse/short-courses',
  },
  {
    title: 'เอกสารเทียบหลักสูตร',
    description: 'เอกสารผลการเทียบหลักสูตรเก่าและหลักสูตรใหม่',
    icon: 'file',
    link: '/browse/course-comparisons',
  },
  {
    title: 'อาจารย์',
    description: 'อาจารย์ประจำวิชาเอกในแต่ละหลักสูตร พร้อมบทบาท',
    icon: 'users',
    link: '/browse/lecturers',
  },
];

@Component({
  selector: 'app-browse-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, BrowseOverview],
  template: `
    <section
      class="mb-8 rounded-2xl bg-gradient-to-br from-brand-800 to-brand-600 px-6 py-10 text-white sm:px-10"
    >
      <p class="text-sm text-blue-100">คณะวิทยาศาสตร์และเทคโนโลยี</p>
      <h1 class="mt-1 text-3xl font-bold">ระบบข้อมูลหลักสูตรและรายวิชา</h1>
      <p class="mt-2 max-w-2xl text-blue-50">
        ค้นหาหลักสูตร โครงสร้างสาขา รายวิชา และเอกสารเทียบหลักสูตรของคณะ
      </p>
      <form
        role="search"
        class="mt-6 flex max-w-2xl flex-col gap-2 sm:flex-row"
        (ngSubmit)="searchCourses()"
      >
        <label for="home-course-search" class="sr-only">ค้นหารายวิชา</label>
        <input
          id="home-course-search"
          name="q"
          class="input text-slate-900"
          type="search"
          placeholder="ค้นหาด้วยรหัสหรือชื่อรายวิชา"
          [(ngModel)]="keyword"
        />
        <button type="submit" class="btn border-white bg-white text-brand-800 hover:bg-brand-50">
          <app-icon name="search" /> ค้นหา
        </button>
      </form>
    </section>

    <section aria-labelledby="browse-sections-heading">
      <h2 id="browse-sections-heading" class="text-lg font-semibold">เลือกข้อมูลที่ต้องการ</h2>
      <p class="mb-4 text-sm text-slate-600">เข้าถึงข้อมูลหลักของคณะได้โดยตรง</p>
      <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
        @for (s of sections; track s.link) {
          <a
            [routerLink]="s.link"
            class="card group flex flex-col p-5 transition hover:-translate-y-0.5 hover:border-brand-200 hover:shadow-md"
          >
            <span
              class="mb-3 flex h-10 w-10 items-center justify-center rounded-xl bg-brand-50 text-brand-800"
              ><app-icon [name]="s.icon" [size]="20"
            /></span>
            <h3 class="font-semibold">{{ s.title }}</h3>
            <p class="mt-1 flex-1 text-sm text-slate-600">{{ s.description }}</p>
            <span class="mt-3 text-sm font-semibold text-brand-700 group-hover:underline"
              >เปิดดู →</span
            >
          </a>
        }
      </div>
    </section>

    <app-browse-overview />

    <p class="mt-6 text-sm text-slate-600">
      ข้อมูลที่แสดงในระบบเป็นข้อมูลที่บันทึกไว้ภายในคณะวิทยาศาสตร์และเทคโนโลยี
    </p>
  `,
})
export class BrowseHome {
  private readonly router = inject(Router);
  protected readonly sections = SECTIONS;
  protected readonly keyword = signal('');

  protected async searchCourses(): Promise<void> {
    const search = this.keyword().trim();
    await this.router.navigate(['/browse/courses'], { queryParams: search ? { search } : {} });
  }
}
