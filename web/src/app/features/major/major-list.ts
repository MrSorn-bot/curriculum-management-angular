import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { Major } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { splitStoredFilePaths } from '../../core/utils/files';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';

interface MajorRow extends Major {
  tqf2: string[];
  career: string[];
}

@Component({
  selector: 'app-major-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Breadcrumb, DocumentViewer, Icon, StatusBadge],
  templateUrl: './major-list.html',
})
export class MajorList {
  /** Route param: present on /curriculums/:curriculumId/majors. */
  readonly curriculumId = input<string>();

  private readonly router = inject(Router);
  private readonly majorApi = inject(MajorApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly contextId = computed(() => toNumberOrNull(this.curriculumId()));
  protected readonly filterCurriculumId = linkedSignal<number | null>(() => this.contextId());
  protected readonly selectedCurriculumId = computed(
    () => this.contextId() ?? this.filterCurriculumId(),
  );

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly reorderingId = signal<number | null>(null);

  protected readonly curriculums = resource({
    loader: async () => (await this.curriculumApi.getAll({ pageIndex: 1, pageSize: 200 })).data,
  });

  protected readonly contextCurriculum = computed(
    () => this.curriculums.value()?.find((c) => c.curriculumId === this.contextId()) ?? null,
  );

  protected readonly majors = resource({
    params: () => ({
      curriculumId: this.selectedCurriculumId(),
      search: this.searchTerm().trim() || null,
    }),
    loader: async ({ params }) => {
      if (!params.curriculumId) return [];
      const page = await this.majorApi.getAll({ ...params, pageIndex: 1, pageSize: 200 });
      return page.data;
    },
  });

  protected readonly rows = computed<MajorRow[]>(() =>
    (this.majors.value() ?? []).map((m) => ({
      ...m,
      tqf2: splitStoredFilePaths(m.tqf2FilePaths),
      career: splitStoredFilePaths(m.careerFilePaths),
    })),
  );
  protected readonly orderOptions = computed(() => this.rows().map((_, i) => i + 1));

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => [
    { label: 'หลักสูตร', link: '/curriculums' },
    { label: this.contextCurriculum()?.curriculumNameTh ?? 'หลักสูตร' },
    { label: 'วิชาเอก / สาขา' },
  ]);

  protected readonly viewerOpen = signal(false);
  protected readonly viewerTitle = signal('');
  protected readonly viewerDocs = signal<DocumentItem[]>([]);
  protected readonly viewerPath = signal<string | null>(null);

  protected onCurriculumChange(value: unknown): void {
    this.filterCurriculumId.set(toNumberOrNull(value));
  }

  protected openDocuments(item: MajorRow, category: 'tqf2' | 'career'): void {
    this.viewerDocs.set([
      ...item.tqf2.map((filePath) => ({ filePath, categoryLabel: 'มคอ.2' })),
      ...item.career.map((filePath) => ({ filePath, categoryLabel: 'แนวทางอาชีพ' })),
    ]);
    this.viewerTitle.set(`เอกสารแนบ: ${item.majorNameTh} (${item.majorCode})`);
    this.viewerPath.set((category === 'tqf2' ? item.tqf2[0] : item.career[0]) ?? null);
    this.viewerOpen.set(true);
  }

  protected async openCreate(): Promise<void> {
    const curriculumId = this.selectedCurriculumId();
    if (!curriculumId) {
      this.toast.error('กรุณาเลือกหลักสูตรก่อนเพิ่มวิชาเอก / สาขา');
      return;
    }
    await this.router.navigate(['/majors/create'], { queryParams: { curriculumId } });
  }

  protected async reorder(item: Major, value: string): Promise<void> {
    const newOrder = Number(value);
    if (newOrder === item.sortOrder || this.reorderingId() !== null) return;
    this.reorderingId.set(item.majorId);
    try {
      await this.majorApi.reorder(item.majorId, newOrder);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'จัดลำดับสาขาวิชาไม่สำเร็จ'));
    } finally {
      this.reorderingId.set(null);
      this.majors.reload();
    }
  }

  protected async remove(item: Major): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบวิชาเอก / สาขา',
      message: `ต้องการลบสาขา “${item.majorNameTh}” ออกจากหลักสูตรนี้หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.majorApi.remove(item.majorId);
      this.toast.success('ลบสาขาวิชาออกจากหลักสูตรสำเร็จ');
      this.majors.reload();
    } catch (error) {
      this.toast.error(
        getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีโครงสร้างหลักสูตรหรือข้อมูลอื่นใช้งานสาขานี้อยู่'),
      );
    }
  }
}
