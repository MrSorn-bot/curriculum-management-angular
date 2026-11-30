import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';

import { AuthStore } from '../../core/auth/auth.store';
import { CurriculumTransfer } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages, splitStoredFilePaths, storedFileName } from '../../core/utils/files';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CoursePairDialog } from './course-pair-dialog';
import { CurriculumTransferDialog, TransferCreatedEvent } from './curriculum-transfer-dialog';

@Component({
  selector: 'app-curriculum-transfer-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DocumentViewer, Icon, StatusBadge, CurriculumTransferDialog, CoursePairDialog],
  templateUrl: './curriculum-transfer-list.html',
})
export class CurriculumTransferList {
  private readonly transferApi = inject(CurriculumTransferApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly fileName = storedFileName;

  protected readonly data = resource({
    loader: async () => {
      const [curriculums, transfers] = await Promise.all([
        fetchAllPages((pageIndex) => this.curriculumApi.getAll({ pageIndex, pageSize: 100 })),
        fetchAllPages((pageIndex) => this.transferApi.getAll({ pageIndex, pageSize: 100 })),
      ]);
      return { curriculums, transfers };
    },
  });

  protected readonly rows = computed(() =>
    (this.data.value()?.transfers ?? []).map((t) => ({
      ...t,
      files: splitStoredFilePaths(t.comparisonFilePaths),
    })),
  );
  protected readonly curriculums = computed(() =>
    [...(this.data.value()?.curriculums ?? [])].sort(
      (a, b) =>
        a.curriculumYear - b.curriculumYear ||
        a.curriculumNameTh.localeCompare(b.curriculumNameTh, 'th'),
    ),
  );

  protected readonly formOpen = signal(false);
  protected readonly editing = signal<CurriculumTransfer | null>(null);
  protected readonly pairing = signal<CurriculumTransfer | null>(null);
  protected readonly pairOpen = signal(false);
  protected readonly pairAuto = signal(false);

  protected readonly viewerOpen = signal(false);
  protected readonly viewerTitle = signal('');
  protected readonly viewerDocs = signal<DocumentItem[]>([]);
  protected readonly viewerPath = signal<string | null>(null);

  protected label(code: string, name: string, year: number): string {
    return `${code} — ${name} (พ.ศ. ${year})`;
  }

  protected openCreate(): void {
    this.editing.set(null);
    this.formOpen.set(true);
  }

  protected openEdit(item: CurriculumTransfer): void {
    this.editing.set(item);
    this.formOpen.set(true);
  }

  protected onCreated(event: TransferCreatedEvent): void {
    // Open on the next task: the create dialog must finish closing and hand focus back to its
    // opener first, so the pair dialog returns focus there instead of to <body> (WCAG 2.4.3).
    setTimeout(() => this.openPairs(event.transfer, event.autoPair));
  }

  protected openPairs(item: CurriculumTransfer, autoPair = false): void {
    this.pairing.set(item);
    this.pairAuto.set(autoPair);
    this.pairOpen.set(true);
  }

  protected preview(item: CurriculumTransfer, files: string[], path: string): void {
    this.viewerTitle.set(
      `เอกสารเทียบหลักสูตร: ${item.oldCurriculumCode} (${item.oldCurriculumYear}) เทียบ ${item.newCurriculumCode} (${item.newCurriculumYear})`,
    );
    this.viewerDocs.set(files.map((filePath) => ({ filePath, categoryLabel: 'เทียบหลักสูตร' })));
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }

  protected async removeFile(item: CurriculumTransfer, path: string): Promise<void> {
    if (!(await this.confirm.confirm(`ต้องการลบไฟล์ “${storedFileName(path)}” หรือไม่?`))) return;
    try {
      await this.transferApi.deleteFile(item.curriculumTransferId, path);
      this.toast.success('ลบไฟล์แล้ว');
      this.data.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบไฟล์ไม่สำเร็จ'));
    }
  }

  protected async remove(item: CurriculumTransfer): Promise<void> {
    const ok = await this.confirm.confirm({
      message: 'ต้องการลบรายการการเทียบหลักสูตรและไฟล์ที่แนบทั้งหมดหรือไม่?',
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.transferApi.remove(item.curriculumTransferId);
      this.toast.success('ลบรายการแล้ว');
      this.data.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ'));
    }
  }
}
