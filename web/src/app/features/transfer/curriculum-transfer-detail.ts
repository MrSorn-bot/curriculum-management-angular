import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import {
  fetchAllPages,
  resolveBackendUrl,
  splitStoredFilePaths,
  storedFileName,
} from '../../core/utils/files';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CoursePairPanel } from './course-pair-panel';
import { CurriculumTransferDialog } from './curriculum-transfer-dialog';

/**
 * One old→new curriculum comparison: both curricula, attached documents and course pairs.
 * `browse` renders the read-only version used by the browsing site.
 */
@Component({
  selector: 'app-curriculum-transfer-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    BackButton,
    Breadcrumb,
    DocumentViewer,
    Icon,
    StatusBadge,
    CoursePairPanel,
    CurriculumTransferDialog,
  ],
  templateUrl: './curriculum-transfer-detail.html',
})
export class CurriculumTransferDetail implements OnInit {
  readonly transferId = input.required<string>();
  readonly browse = input(false);
  /** `?autoPair=1` is set right after creating a comparison: pair matching courses once. */
  readonly autoPair = input<string>();

  private readonly api = inject(CurriculumTransferApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthStore);

  protected readonly fileName = storedFileName;
  protected readonly url = resolveBackendUrl;

  protected readonly id = computed(() => toNumberOrNull(this.transferId()) ?? 0);
  protected readonly canManage = computed(() => !this.browse() && this.auth.isStaff());
  protected readonly listLink = computed(() =>
    this.browse() ? '/browse/course-comparisons' : '/curriculum-transfers',
  );

  protected readonly transfer = resource({
    params: () => ({ id: this.id(), browse: this.browse() }),
    loader: async ({ params }) => {
      if (!params.id) throw new Error('เลขอ้างอิงการเทียบหลักสูตรไม่ถูกต้อง');
      const transfer = await this.api.getById(params.id);
      // The browsing site lists active comparisons only, so a direct link to an inactive one
      // must not reveal it there either.
      if (params.browse && transfer.status !== 'ACTIVE')
        throw new Error('ไม่พบเอกสารการเทียบหลักสูตรนี้');
      return transfer;
    },
  });

  /** Curricula for the edit dialog; loaded only for staff on the management page. */
  private readonly curriculumOptions = resource({
    params: () => (this.canManage() ? true : undefined),
    loader: () =>
      fetchAllPages((pageIndex) => this.curriculumApi.getAll({ pageIndex, pageSize: 100 })),
  });
  protected readonly curriculums = computed(() =>
    [...(this.curriculumOptions.value() ?? [])].sort(
      (a, b) =>
        a.curriculumYear - b.curriculumYear ||
        a.curriculumNameTh.localeCompare(b.curriculumNameTh, 'th'),
    ),
  );

  /**
   * The loaded comparison, or null while loading or failed. `transfer.value()` throws while the
   * resource is in an error state, so everything else reads this instead.
   */
  protected readonly loaded = computed(() =>
    this.transfer.hasValue() ? this.transfer.value() : null,
  );

  protected readonly files = computed(() =>
    splitStoredFilePaths(this.loaded()?.comparisonFilePaths),
  );
  /** Follows the loaded value, and the panel's count after each pairing change. */
  protected readonly pairCount = linkedSignal(() => this.loaded()?.coursePairCount ?? 0);
  protected readonly loadError = computed(() => {
    const error = this.transfer.error();
    if (!error) return '';
    return error instanceof Error && !('status' in error)
      ? error.message
      : getApiErrorMessage(error, 'ไม่พบเอกสารการเทียบหลักสูตรนี้');
  });
  protected readonly title = computed(() => {
    const t = this.loaded();
    return t
      ? `${t.oldCurriculumCode} (${t.oldCurriculumYear}) → ${t.newCurriculumCode} (${t.newCurriculumYear})`
      : 'รายละเอียดการเทียบหลักสูตร';
  });

  /** The comparison to auto-pair, kept by id so moving to another comparison does not pair it too. */
  private readonly autoPairId = signal<number | null>(null);
  protected readonly shouldAutoPair = computed(
    () => this.canManage() && this.autoPairId() === this.id(),
  );

  protected readonly formOpen = signal(false);
  protected readonly viewerOpen = signal(false);
  protected readonly viewerPath = signal<string | null>(null);
  protected readonly viewerDocs = computed<DocumentItem[]>(() =>
    this.files().map((filePath) => ({ filePath, categoryLabel: 'เทียบหลักสูตร' })),
  );

  ngOnInit(): void {
    if (this.autoPair() !== '1') return;
    this.autoPairId.set(this.id());
    // Drop the flag from the URL so a refresh or a shared link does not pair again.
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { autoPair: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected preview(path: string | null): void {
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }

  protected async removeFile(path: string): Promise<void> {
    const t = this.loaded();
    if (!t) return;
    if (!(await this.confirm.confirm(`ต้องการลบไฟล์ “${storedFileName(path)}” หรือไม่?`))) return;
    try {
      this.transfer.set(await this.api.deleteFile(t.curriculumTransferId, path));
      this.toast.success('ลบไฟล์แล้ว');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบไฟล์ไม่สำเร็จ'));
    }
  }

  protected async remove(): Promise<void> {
    const t = this.loaded();
    if (!t) return;
    const ok = await this.confirm.confirm({
      message: 'ต้องการลบรายการการเทียบหลักสูตรและไฟล์ที่แนบทั้งหมดหรือไม่?',
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(t.curriculumTransferId);
      this.toast.success('ลบรายการแล้ว');
      await this.router.navigateByUrl('/curriculum-transfers');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ'));
    }
  }
}
