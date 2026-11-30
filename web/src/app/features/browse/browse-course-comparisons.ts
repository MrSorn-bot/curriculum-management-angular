import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import { CurriculumTransfer } from '../../core/models';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import {
  fetchAllPages,
  resolveBackendUrl,
  splitStoredFilePaths,
  storedFileName,
} from '../../core/utils/files';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { CoursePairDialog } from '../transfer/course-pair-dialog';

@Component({
  selector: 'app-browse-course-comparisons',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Breadcrumb, DocumentViewer, Icon, CoursePairDialog],
  template: `
    <app-breadcrumb
      [items]="[{ label: 'หน้าหลัก', link: '/browse' }, { label: 'เอกสารเทียบหลักสูตร' }]"
    />
    <header class="mb-6">
      <p class="text-sm font-semibold text-brand-700">ข้อมูลการเทียบ</p>
      <h1 class="page-title">เอกสารเทียบหลักสูตร</h1>
      <p class="page-subtitle">ค้นหาและเปิดดูเอกสารผลการเทียบและคู่รายวิชาที่คณะจัดเก็บไว้ในระบบ</p>
    </header>

    <div class="card mb-4 p-4" role="search" aria-label="ค้นหาเอกสารเทียบหลักสูตร">
      <label class="field-label" for="bcc-search">ค้นหา</label>
      <input
        id="bcc-search"
        class="input"
        type="search"
        placeholder="ชื่อ รหัส หรือปีหลักสูตร"
        [(ngModel)]="search"
      />
      <span class="sr-only" role="status">พบ {{ rows().length }} รายการ</span>
    </div>

    @if (data.error()) {
      <p
        class="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-red-800"
        role="alert"
      >
        ไม่สามารถโหลดเอกสารการเทียบหลักสูตรได้
      </p>
    }
    @if (data.isLoading()) {
      <p class="card p-10 text-center text-slate-500" role="status">กำลังโหลดข้อมูล...</p>
    } @else {
      <div class="grid gap-4 lg:grid-cols-2">
        @for (row of rows(); track row.item.curriculumTransferId) {
          <article class="card p-5">
            <div class="mb-4 grid items-center gap-3 sm:grid-cols-[1fr_auto_1fr]">
              <div>
                <span class="text-xs text-slate-600">หลักสูตรเก่า</span>
                <strong class="block">{{ row.item.oldCurriculumNameTh }}</strong>
                <span class="text-sm text-slate-600"
                  >{{ row.item.oldCurriculumCode }} · พ.ศ. {{ row.item.oldCurriculumYear }}</span
                >
              </div>
              <app-icon name="chevron-right" class="hidden text-slate-500 sm:inline-flex" />
              <div>
                <span class="text-xs text-slate-600">หลักสูตรใหม่</span>
                <strong class="block">{{ row.item.newCurriculumNameTh }}</strong>
                <span class="text-sm text-slate-600"
                  >{{ row.item.newCurriculumCode }} · พ.ศ. {{ row.item.newCurriculumYear }}</span
                >
              </div>
            </div>
            <div class="mb-2 flex items-center justify-between">
              <h2 class="text-sm font-semibold">เอกสารแนบ</h2>
              @if (row.files.length > 1) {
                <button
                  type="button"
                  class="btn btn-secondary btn-sm"
                  (click)="open(row.item, row.files, null)"
                >
                  เปิดดูทั้งหมด ({{ row.files.length }})
                </button>
              }
            </div>
            @for (f of row.files; track f) {
              <div
                class="mb-2 flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-2"
              >
                <span class="badge badge-red">PDF</span>
                <span class="min-w-0 flex-1 truncate text-sm" [title]="fileName(f)">{{
                  fileName(f)
                }}</span>
                <button
                  [attr.aria-label]="'เปิดดู ' + fileName(f)"
                  type="button"
                  class="btn btn-secondary btn-sm"
                  (click)="open(row.item, row.files, f)"
                >
                  <app-icon name="eye" [size]="14" /> เปิดดู
                </button>
                <a
                  class="btn btn-ghost btn-sm"
                  [href]="url(f)"
                  [attr.download]="fileName(f)"
                  [attr.aria-label]="'ดาวน์โหลด ' + fileName(f)"
                  ><app-icon name="download" [size]="14"
                /></a>
              </div>
            } @empty {
              <p class="text-sm text-slate-500">ยังไม่มีไฟล์เอกสาร</p>
            }
            <div class="mt-4 flex items-center justify-between border-t border-slate-200 pt-3">
              <h2 class="text-sm font-semibold">คู่รายวิชาที่เทียบ ({{ row.item.coursePairCount }} คู่)</h2>
              @if (row.item.coursePairCount) {
                <button
                  type="button"
                  class="btn btn-secondary btn-sm"
                  [attr.aria-label]="
                    'ดูคู่รายวิชา ' + row.item.oldCurriculumCode + ' เทียบ ' + row.item.newCurriculumCode
                  "
                  (click)="openPairs(row.item)"
                >
                  <app-icon name="swap" [size]="14" /> ดูคู่รายวิชา
                </button>
              } @else {
                <span class="text-sm text-slate-500">ยังไม่มีการจับคู่</span>
              }
            </div>
          </article>
        } @empty {
          <p class="card col-span-full p-10 text-center text-slate-500">ไม่พบเอกสารการเทียบหลักสูตร</p>
        }
      </div>
    }

    <app-document-viewer
      [(open)]="viewerOpen"
      [heading]="viewerTitle()"
      [documents]="viewerDocs()"
      [initialFilePath]="viewerPath()"
    />
    <app-course-pair-dialog [(open)]="pairOpen" [transfer]="pairing()" />
  `,
})
export class BrowseCourseComparisons {
  private readonly api = inject(CurriculumTransferApi);

  protected readonly fileName = storedFileName;
  protected readonly url = resolveBackendUrl;
  protected readonly search = signal('');

  protected readonly data = resource({
    loader: () =>
      fetchAllPages((pageIndex) => this.api.getAll({ status: 'ACTIVE', pageIndex, pageSize: 100 })),
  });

  protected readonly rows = computed(() => {
    const keyword = this.search().trim().toLowerCase();
    return (this.data.value() ?? [])
      .filter((t) => t.status === 'ACTIVE')
      .filter(
        (t) =>
          !keyword ||
          [
            t.oldCurriculumCode,
            t.oldCurriculumNameTh,
            t.oldCurriculumYear,
            t.newCurriculumCode,
            t.newCurriculumNameTh,
            t.newCurriculumYear,
          ]
            .join(' ')
            .toLowerCase()
            .includes(keyword),
      )
      .map((item) => ({ item, files: splitStoredFilePaths(item.comparisonFilePaths) }));
  });

  protected readonly viewerOpen = signal(false);
  protected readonly viewerTitle = signal('');
  protected readonly viewerDocs = signal<DocumentItem[]>([]);
  protected readonly viewerPath = signal<string | null>(null);

  protected readonly pairOpen = signal(false);
  protected readonly pairing = signal<CurriculumTransfer | null>(null);

  protected openPairs(item: CurriculumTransfer): void {
    this.pairing.set(item);
    this.pairOpen.set(true);
  }

  protected open(item: CurriculumTransfer, files: string[], path: string | null): void {
    this.viewerTitle.set(`เอกสารเทียบหลักสูตร: ${item.oldCurriculumCode} → ${item.newCurriculumCode}`);
    this.viewerDocs.set(files.map((filePath) => ({ filePath, categoryLabel: 'เทียบหลักสูตร' })));
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }
}
