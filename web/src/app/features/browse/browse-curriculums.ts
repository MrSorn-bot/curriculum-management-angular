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

import { DegreeLevel } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { DEGREE_LEVELS, degreeLevelLabel } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { Pagination } from '../../shared/ui/pagination';
import { StatusBadge } from '../../shared/ui/status-badge';

@Component({
  selector: 'app-browse-curriculums',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Breadcrumb, Pagination, StatusBadge],
  template: `
    <app-breadcrumb [items]="[{ label: 'หน้าหลัก', link: '/browse' }, { label: 'หลักสูตร' }]" />
    <header class="mb-6">
      <p class="text-sm font-semibold text-brand-700">ข้อมูลการศึกษา</p>
      <h1 class="page-title">หลักสูตร</h1>
      <p class="page-subtitle">ค้นหาและดูข้อมูลหลักสูตรของคณะวิทยาศาสตร์และเทคโนโลยี</p>
    </header>

    <div
      class="card mb-4 grid gap-4 p-4 sm:grid-cols-2 lg:grid-cols-4"
      role="search"
      aria-label="ค้นหาและกรองหลักสูตร"
    >
      <div class="sm:col-span-2 lg:col-span-1">
        <label class="field-label" for="bc-search">ค้นหา</label>
        <input
          id="bc-search"
          class="input"
          type="search"
          placeholder="รหัสหรือชื่อหลักสูตร"
          [ngModel]="search()"
          (ngModelChange)="update(search, $event)"
        />
      </div>
      <div>
        <label class="field-label" for="bc-year">ปีหลักสูตร (พ.ศ.)</label>
        <input
          id="bc-year"
          class="input"
          type="number"
          min="2400"
          max="2700"
          [ngModel]="year()"
          (ngModelChange)="update(year, toNumber($event))"
        />
      </div>
      <div>
        <label class="field-label" for="bc-level">ระดับ</label>
        <select
          id="bc-level"
          class="input"
          [ngModel]="level()"
          (ngModelChange)="update(level, $event)"
        >
          <option value="">ทุกระดับหลักสูตร</option>
          @for (l of levels; track l.value) {
            <option [value]="l.value">{{ l.label }}</option>
          }
        </select>
      </div>
      <div>
        <label class="field-label" for="bc-status">สถานะ</label>
        <select
          id="bc-status"
          class="input"
          [ngModel]="status()"
          (ngModelChange)="update(status, $event)"
        >
          <option value="">ทุกสถานะ</option>
          <option value="ACTIVE">ใช้งาน</option>
          <option value="INACTIVE">ไม่ใช้งาน</option>
        </select>
      </div>
    </div>

    @if (list.error()) {
      <p
        class="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-red-800"
        role="alert"
      >
        ไม่สามารถโหลดข้อมูลหลักสูตรได้ กรุณาลองใหม่อีกครั้ง
      </p>
    }
    @if (list.isLoading()) {
      <p class="card p-10 text-center text-slate-500" role="status">กำลังโหลดข้อมูล...</p>
    } @else {
      <div class="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        @for (c of list.value()?.data ?? []; track c.curriculumId) {
          <article class="card flex flex-col p-5">
            <span class="text-sm font-semibold text-brand-700">{{ c.curriculumCode }}</span>
            <h2 class="mt-1 text-lg font-bold">{{ c.curriculumNameTh }}</h2>
            <p class="text-sm text-slate-600">{{ c.curriculumNameEn || '-' }}</p>
            <div class="my-3 flex flex-wrap gap-2 text-xs">
              <span class="badge badge-blue">พ.ศ. {{ c.curriculumYear }}</span>
              <span class="badge badge-gray">{{ levelLabel(c.degreeLevel) }}</span>
              <span class="badge badge-gray">เริ่มใช้ {{ c.startAcademicYear }}</span>
              <app-status-badge [status]="c.status" />
            </div>
            <a
              class="btn btn-primary mt-auto"
              [routerLink]="['/browse/curriculums', c.curriculumId]"
              >ดูรายละเอียด</a
            >
          </article>
        } @empty {
          <p class="card col-span-full p-10 text-center text-slate-500">ไม่พบข้อมูล</p>
        }
      </div>
    }
    @if (list.value(); as p) {
      <app-pagination
        [pageIndex]="p.pageIndex"
        [totalPages]="p.totalPages"
        [totalCount]="p.totalCount"
        [loading]="list.isLoading()"
        (pageChange)="page.set($event)"
      />
    }
  `,
})
export class BrowseCurriculums {
  private readonly api = inject(CurriculumApi);

  protected readonly levels = DEGREE_LEVELS;
  protected readonly levelLabel = degreeLevelLabel;
  protected readonly toNumber = toNumberOrNull;

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly year = signal<number | null>(null);
  protected readonly level = signal<DegreeLevel | ''>('');
  protected readonly status = signal('');
  protected readonly page = signal(1);

  protected readonly list = resource({
    params: () => ({
      search: this.searchTerm().trim() || null,
      year: this.year(),
      degreeLevel: this.level() || null,
      status: this.status() || null,
      pageIndex: this.page(),
    }),
    loader: ({ params }) => this.api.getAll({ ...params, pageSize: 20 }),
  });

  protected readonly total = computed(() => this.list.value()?.totalCount ?? 0);

  /** Any filter change starts again from page 1. */
  protected update<T>(target: { set(value: T): void }, value: T): void {
    target.set(value);
    this.page.set(1);
  }
}
