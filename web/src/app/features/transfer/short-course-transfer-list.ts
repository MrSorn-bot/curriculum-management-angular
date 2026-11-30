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

import { AuthStore } from '../../core/auth/auth.store';
import {
  ShortCourseTransferSourceQueryParams,
  ShortCourseTransferSourceSummary,
} from '../../core/models';
import { ShortCourseTransferApi } from '../../core/services/transfer.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import { shortCourseReference } from '../../core/utils/labels';
import { debouncedSignal } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { StatusBadge } from '../../shared/ui/status-badge';
import { ShortCourseEditDialog } from './short-course-edit-dialog';

type SortBy = NonNullable<ShortCourseTransferSourceQueryParams['sortBy']>;

@Component({
  selector: 'app-short-course-transfer-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, PdfActions, StatusBadge, ShortCourseEditDialog],
  templateUrl: './short-course-transfer-list.html',
})
export class ShortCourseTransferList {
  private readonly api = inject(ShortCourseTransferApi);
  protected readonly auth = inject(AuthStore);

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly status = signal<'' | 'ACTIVE' | 'INACTIVE'>('');
  protected readonly sortBy = signal<SortBy>('sourceCourseNameTh');
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');
  protected readonly editOpen = signal(false);
  protected readonly editId = signal<number | null>(null);

  protected readonly filters = computed(() => ({
    search: this.searchTerm().trim() || null,
    status: this.status() || null,
  }));

  protected readonly sources = resource({
    params: () => ({
      ...this.filters(),
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
    }),
    loader: ({ params }) =>
      fetchAllPages((pageIndex) => this.api.getSources({ ...params, pageIndex, pageSize: 100 })),
  });

  protected readonly loadError = computed(() =>
    this.sources.error()
      ? getApiErrorMessage(this.sources.error(), 'โหลดข้อมูลคลังหน่วยกิตไม่สำเร็จ')
      : '',
  );

  protected label(item: ShortCourseTransferSourceSummary): string {
    return `${shortCourseReference(item.sourceCourseId, item.sourceCourseCode)} - ${item.sourceCourseNameTh}`;
  }

  protected openEdit(id: number | null): void {
    this.editId.set(id);
    this.editOpen.set(true);
  }

  protected clearFilters(): void {
    this.search.set('');
    this.status.set('');
    this.sortBy.set('sourceCourseNameTh');
    this.sortDirection.set('asc');
  }
}
