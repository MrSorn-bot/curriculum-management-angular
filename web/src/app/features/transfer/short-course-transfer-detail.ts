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

import { AuthStore } from '../../core/auth/auth.store';
import { ShortCourseTransfer } from '../../core/models';
import { CourseApi } from '../../core/services/course.service';
import { ShortCourseTransferApi } from '../../core/services/transfer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import { shortCourseReference } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Icon } from '../../shared/ui/icon';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { StatusBadge } from '../../shared/ui/status-badge';
import { ShortCourseEditDialog } from './short-course-edit-dialog';
import { ShortCourseTransferDialog } from './short-course-transfer-dialog';

@Component({
  selector: 'app-short-course-transfer-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    BackButton,
    Icon,
    PdfActions,
    StatusBadge,
    ShortCourseEditDialog,
    ShortCourseTransferDialog,
  ],
  templateUrl: './short-course-transfer-detail.html',
})
export class ShortCourseTransferDetail {
  readonly sourceCourseId = input.required<string>();

  private readonly courseApi = inject(CourseApi);
  private readonly transferApi = inject(ShortCourseTransferApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly id = computed(() => toNumberOrNull(this.sourceCourseId()) ?? 0);
  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly status = signal<'' | 'ACTIVE' | 'INACTIVE'>('');
  protected readonly sortBy = signal('targetCourseNameTh');
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');

  protected readonly transferOpen = signal(false);
  protected readonly editingTransfer = signal<ShortCourseTransfer | null>(null);
  protected readonly courseEditOpen = signal(false);

  protected readonly source = resource({
    params: () => this.id(),
    loader: async ({ params }) => {
      if (!params) throw new Error('เลขอ้างอิงหลักสูตร/รายวิชาระยะสั้นไม่ถูกต้อง');
      const course = await this.courseApi.getById(params);
      if (course.courseType !== 1) throw new Error('รายการที่เลือกไม่ใช่หลักสูตร/รายวิชาระยะสั้น');
      return course;
    },
  });

  protected readonly filters = computed(() => ({
    sourceCourseId: this.id(),
    search: this.searchTerm().trim() || null,
    status: this.status() || null,
  }));

  protected readonly items = resource({
    params: () => ({
      ...this.filters(),
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
    }),
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        this.transferApi.getAll({ ...params, pageIndex, pageSize: 100 }),
      ),
  });

  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly sourceValue = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  /** `value()` throws while the resource is in an error state; read this instead. */
  protected readonly itemsValue = computed(() =>
    this.items.hasValue() ? this.items.value() : undefined,
  );
  protected readonly sourceLabel = computed(() => {
    const s = this.sourceValue();
    return s
      ? `${shortCourseReference(s.courseId, s.courseCode)} - ${s.courseNameTh}`
      : `#${this.id()}`;
  });
  protected readonly sourceError = computed(() => {
    const error = this.source.error();
    if (!error) return '';
    return error instanceof Error && !('status' in error)
      ? error.message
      : getApiErrorMessage(error, 'ไม่พบหลักสูตร/รายวิชาระยะสั้นที่เลือก');
  });
  protected readonly courseCount = computed(
    () => new Set((this.itemsValue() ?? []).map((i) => i.targetCourseId)).size,
  );
  protected readonly totalCredits = computed(() =>
    (this.itemsValue() ?? []).reduce((t, i) => t + i.transferCredits, 0),
  );

  protected targetLabel(item: ShortCourseTransfer): string {
    return `${item.targetCourseCode?.trim() || `#${item.targetCourseId}`} - ${item.targetCourseNameTh}`;
  }

  protected openTransfer(item: ShortCourseTransfer | null): void {
    this.editingTransfer.set(item);
    this.transferOpen.set(true);
  }

  protected clearFilters(): void {
    this.search.set('');
    this.status.set('');
    this.sortBy.set('targetCourseNameTh');
    this.sortDirection.set('asc');
  }

  protected onCourseSaved(): void {
    this.source.reload();
    this.items.reload();
  }

  protected async remove(item: ShortCourseTransfer): Promise<void> {
    if (!(await this.confirm.confirm({ message: 'ต้องการลบรายการนี้หรือไม่?', confirmText: 'ลบ' })))
      return;
    try {
      await this.transferApi.remove(item.shortCourseTransferId);
      this.toast.success('ลบรายการแล้ว');
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ'));
    }
  }
}
