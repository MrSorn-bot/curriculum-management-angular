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
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { MajorDocumentsDialog } from './major-documents-dialog';
import { MajorRemoval } from './major-removal.service';

@Component({
  selector: 'app-major-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    BackButton,
    Breadcrumb,
    MajorDocumentsDialog,
    Icon,
    StatusBadge,
  ],
  templateUrl: './major-list.html',
})
export class MajorList {
  /** Route param: present on /curriculums/:curriculumId/majors. */
  readonly curriculumId = input<string>();

  private readonly router = inject(Router);
  private readonly majorApi = inject(MajorApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly majorRemoval = inject(MajorRemoval);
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

  /** value() throws while the resource is in error, so read it only when there is one. */
  protected readonly rows = computed<Major[]>(() =>
    this.majors.hasValue() ? this.majors.value() : [],
  );
  protected readonly orderOptions = computed(() => this.rows().map((_, i) => i + 1));

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => [
    { label: 'หลักสูตร', link: '/curriculums' },
    { label: this.contextCurriculum()?.curriculumNameTh ?? 'หลักสูตร' },
    { label: 'วิชาเอก / สาขา' },
  ]);

  protected readonly documentsOpen = signal(false);
  private readonly documentsMajorId = signal<number | null>(null);
  /** Read from the loaded list, so the dialog follows the reload after its files change. */
  protected readonly documentsMajor = computed(
    () => this.rows().find((major) => major.majorId === this.documentsMajorId()) ?? null,
  );

  protected onCurriculumChange(value: unknown): void {
    this.filterCurriculumId.set(toNumberOrNull(value));
  }

  protected openDocuments(item: Major): void {
    this.documentsMajorId.set(item.majorId);
    this.documentsOpen.set(true);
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
    if (await this.majorRemoval.remove(item)) this.majors.reload();
  }
}
