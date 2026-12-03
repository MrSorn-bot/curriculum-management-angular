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

import { LecturerMajorRole } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { LecturerApi } from '../../core/services/lecturer.service';
import { fetchAllPages } from '../../core/utils/files';
import { toNumberOrNull } from '../../core/utils/signals';
import { Avatar } from '../../shared/ui/avatar';
import { Breadcrumb } from '../../shared/ui/breadcrumb';

interface MajorLecturer {
  lecturerId: number;
  name: string;
  lecturerNameEn: string | null;
  academicRank: string | null;
  imagePath: string | null;
  roles: string[];
  sortOrder: number;
}

interface MajorGroup {
  majorId: number;
  majorNameTh: string;
  majorNameEn: string | null;
  lecturers: MajorLecturer[];
}

interface CurriculumGroup {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  majors: MajorGroup[];
}

const nameOf = (r: LecturerMajorRole) => [r.prefixTh, r.lecturerNameTh].filter(Boolean).join(' ');

@Component({
  selector: 'app-browse-lecturers',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Avatar, Breadcrumb],
  template: `
    <app-breadcrumb [items]="[{ label: 'หน้าหลัก', link: '/browse' }, { label: 'อาจารย์' }]" />
    <header class="mb-6">
      <p class="text-sm font-semibold text-brand-700">บุคลากร</p>
      <h1 class="page-title">อาจารย์</h1>
      <p class="page-subtitle">อาจารย์ประจำวิชาเอกในแต่ละหลักสูตร พร้อมบทบาท</p>
    </header>

    <div
      class="card mb-4 grid gap-4 p-4 sm:grid-cols-2 lg:grid-cols-3"
      role="search"
      aria-label="ค้นหาอาจารย์"
    >
      <div>
        <label class="field-label" for="bl-curriculum">หลักสูตร</label>
        <select
          id="bl-curriculum"
          class="input"
          [ngModel]="selectedCurriculumId() ?? ''"
          (ngModelChange)="selectCurriculum($event)"
        >
          <option value="">ทุกหลักสูตร</option>
          @for (c of curriculums.value() ?? []; track c.curriculumId) {
            <option [value]="c.curriculumId">
              {{ c.curriculumCode }} — {{ c.curriculumNameTh }}
            </option>
          }
        </select>
      </div>
      <div>
        <label class="field-label" for="bl-major">วิชาเอก</label>
        <select
          id="bl-major"
          class="input"
          [ngModel]="selectedMajorId() ?? ''"
          (ngModelChange)="selectMajor($event)"
        >
          <option value="">ทุกวิชาเอก</option>
          @for (m of majorOptions(); track m.majorId) {
            <option [value]="m.majorId">{{ m.label }}</option>
          }
        </select>
      </div>
      <div>
        <label class="field-label" for="bl-search">ค้นหา</label>
        <input
          id="bl-search"
          class="input"
          type="search"
          placeholder="ชื่อ ตำแหน่ง บทบาท หรือวิชาเอก"
          [(ngModel)]="search"
        />
      </div>
    </div>

    @if (roles.error()) {
      <p
        class="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-red-800"
        role="alert"
      >
        ไม่สามารถโหลดข้อมูลอาจารย์ได้ กรุณาลองใหม่อีกครั้ง
      </p>
    }
    @if (roles.isLoading()) {
      <p class="card p-10 text-center text-slate-500" role="status">กำลังโหลดข้อมูล...</p>
    } @else {
      <p class="mb-3 text-sm text-slate-600" aria-live="polite">
        พบอาจารย์ {{ lecturerCount() }} คน
      </p>
      @for (c of groups(); track c.curriculumId) {
        <section class="mb-6" [attr.aria-labelledby]="'bl-c-' + c.curriculumId">
          <h2 [id]="'bl-c-' + c.curriculumId" class="mb-3 text-lg font-semibold">
            {{ c.curriculumCode }} — {{ c.curriculumNameTh }}
          </h2>
          @for (m of c.majors; track m.majorId) {
            <article class="card mb-3 p-4">
              <h3 class="font-semibold">{{ m.majorNameTh }}</h3>
              @if (m.majorNameEn) {
                <p class="text-sm text-slate-600">{{ m.majorNameEn }}</p>
              }
              <ul class="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
                @for (l of m.lecturers; track l.lecturerId) {
                  <li class="flex items-center gap-3 rounded-lg border border-slate-200 p-3">
                    <app-avatar [imagePath]="l.imagePath" [name]="l.name" [size]="48" />
                    <div class="min-w-0">
                      <strong class="block">{{ l.name }}</strong>
                      <span class="block text-xs text-slate-600">{{ l.academicRank || '' }}</span>
                      <span class="block text-xs text-brand-800">{{ l.roles.join(', ') }}</span>
                    </div>
                  </li>
                }
              </ul>
            </article>
          }
        </section>
      } @empty {
        <p class="card p-10 text-center text-slate-500">ไม่พบข้อมูลอาจารย์</p>
      }
    }
  `,
})
export class BrowseLecturers {
  /** `?curriculumId=` and `?majorId=` keep the chosen filters in the URL so links can share them. */
  readonly curriculumId = input<string>();
  readonly majorId = input<string>();

  private readonly router = inject(Router);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly lecturerApi = inject(LecturerApi);

  protected readonly selectedCurriculumId = computed(() => toNumberOrNull(this.curriculumId()));
  protected readonly selectedMajorId = computed(() => toNumberOrNull(this.majorId()));
  protected readonly search = signal('');

  protected readonly curriculums = resource({
    loader: () =>
      fetchAllPages((pageIndex) => this.curriculumApi.getAll({ pageIndex, pageSize: 100 })),
  });

  protected readonly roles = resource({
    params: () => this.selectedCurriculumId(),
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        this.lecturerApi.getRoles({ curriculumId: params, pageIndex, pageSize: 200 }),
      ),
  });

  /** Majors present in the loaded roles; the curriculum code tells same-named majors apart. */
  protected readonly majorOptions = computed(() => {
    const majors = new Map<number, string>();
    for (const r of this.roles.value() ?? []) {
      if (!majors.has(r.majorId)) majors.set(r.majorId, `${r.majorNameTh} · ${r.curriculumCode}`);
    }
    return [...majors.entries()]
      .map(([majorId, label]) => ({ majorId, label }))
      .sort((a, b) => a.label.localeCompare(b.label, 'th'));
  });

  protected readonly groups = computed<CurriculumGroup[]>(() => {
    const keyword = this.search().trim().toLocaleLowerCase('th-TH');
    const majorId = this.selectedMajorId();
    const map = new Map<number, CurriculumGroup>();
    for (const r of this.roles.value() ?? []) {
      if (r.lecturerStatus && r.lecturerStatus !== 'ACTIVE') continue;
      if (majorId !== null && r.majorId !== majorId) continue;
      const text = [
        nameOf(r),
        r.lecturerNameEn ?? '',
        r.academicRank ?? '',
        r.roleType,
        r.majorNameTh,
        r.curriculumNameTh,
      ]
        .join(' ')
        .toLocaleLowerCase('th-TH');
      if (keyword && !text.includes(keyword)) continue;

      let curriculum = map.get(r.curriculumId);
      if (!curriculum) {
        curriculum = {
          curriculumId: r.curriculumId,
          curriculumCode: r.curriculumCode,
          curriculumNameTh: r.curriculumNameTh,
          majors: [],
        };
        map.set(r.curriculumId, curriculum);
      }
      let major = curriculum.majors.find((m) => m.majorId === r.majorId);
      if (!major) {
        major = {
          majorId: r.majorId,
          majorNameTh: r.majorNameTh,
          majorNameEn: r.majorNameEn,
          lecturers: [],
        };
        curriculum.majors.push(major);
      }
      // A lecturer may hold several roles in one major: list them once with every role.
      const existing = major.lecturers.find((l) => l.lecturerId === r.lecturerId);
      if (existing) {
        if (!existing.roles.includes(r.roleType)) existing.roles.push(r.roleType);
        existing.sortOrder = Math.min(existing.sortOrder, r.sortOrder);
      } else {
        major.lecturers.push({
          lecturerId: r.lecturerId,
          name: nameOf(r),
          lecturerNameEn: r.lecturerNameEn,
          academicRank: r.academicRank,
          imagePath: r.lecturerImagePath ?? null,
          roles: [r.roleType],
          sortOrder: r.sortOrder,
        });
      }
    }
    const result = [...map.values()];
    for (const c of result) {
      c.majors.sort((a, b) => a.majorNameTh.localeCompare(b.majorNameTh, 'th'));
      for (const m of c.majors) m.lecturers.sort((a, b) => a.sortOrder - b.sortOrder);
    }
    return result.sort((a, b) => a.curriculumCode.localeCompare(b.curriculumCode, 'th'));
  });

  protected readonly lecturerCount = computed(
    () =>
      new Set(
        this.groups().flatMap((c) => c.majors.flatMap((m) => m.lecturers.map((l) => l.lecturerId))),
      ).size,
  );

  /** A major belongs to one curriculum, so changing the curriculum clears the major filter. */
  protected selectCurriculum(value: unknown): void {
    const id = toNumberOrNull(value);
    void this.router.navigate([], {
      queryParams: id ? { curriculumId: id } : {},
      replaceUrl: true,
    });
  }

  protected selectMajor(value: unknown): void {
    const id = toNumberOrNull(value);
    void this.router.navigate([], {
      queryParams: { curriculumId: this.selectedCurriculumId(), majorId: id },
      replaceUrl: true,
    });
  }
}
