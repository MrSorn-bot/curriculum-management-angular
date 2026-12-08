import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { CurriculumTransfer } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages, splitStoredFilePaths } from '../../core/utils/files';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CurriculumTransferDialog, TransferCreatedEvent } from './curriculum-transfer-dialog';

@Component({
  selector: 'app-curriculum-transfer-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, StatusBadge, CurriculumTransferDialog],
  templateUrl: './curriculum-transfer-list.html',
})
export class CurriculumTransferList {
  private readonly transferApi = inject(CurriculumTransferApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);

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
      fileCount: splitStoredFilePaths(t.comparisonFilePaths).length,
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

  /** A new comparison continues on its detail page, where course pairing happens. */
  protected onCreated(event: TransferCreatedEvent): void {
    void this.router.navigate(['/curriculum-transfers', event.transfer.curriculumTransferId], {
      queryParams: event.autoPair ? { autoPair: 1 } : {},
    });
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
