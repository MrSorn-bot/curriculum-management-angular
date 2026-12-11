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
import { RouterLink } from '@angular/router';

import { LecturerMajorRole } from '../../core/models';
import { LecturerApi } from '../../core/services/lecturer.service';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { formatThaiDate } from '../../core/utils/labels';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { Avatar } from '../../shared/ui/avatar';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb, BreadcrumbItem } from '../../shared/ui/breadcrumb';
import { Icon } from '../../shared/ui/icon';
import { MajorLecturerDialog, MajorLecturerDialogMode } from './major-lecturer-dialog';

@Component({
  selector: 'app-major-lecturers',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Avatar, BackButton, Breadcrumb, Icon, MajorLecturerDialog],
  templateUrl: './major-lecturers.html',
})
export class MajorLecturers {
  readonly curriculumId = input<string>();
  readonly majorId = input.required<string>();

  /** The curriculum's majors: where "ย้อนกลับ" goes when the page was opened directly. */
  protected readonly backLink = computed(() => {
    const curriculumId = toNumberOrNull(this.curriculumId());
    return curriculumId ? ['/curriculums', curriculumId, 'majors'] : ['/curriculums'];
  });

  private readonly majorApi = inject(MajorApi);
  private readonly lecturerApi = inject(LecturerApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  protected readonly formatDate = formatThaiDate;
  protected readonly id = computed(() => toNumberOrNull(this.majorId()) ?? 0);
  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly reorderingId = signal<number | null>(null);

  protected readonly dialogMode = signal<MajorLecturerDialogMode | null>(null);
  protected readonly editingRole = signal<LecturerMajorRole | null>(null);

  protected readonly major = resource({
    params: () => this.id(),
    loader: ({ params }) => this.majorApi.getById(params),
  });

  protected readonly roles = resource({
    params: () => ({ majorId: this.id(), search: this.searchTerm().trim() || null }),
    loader: async ({ params }) =>
      (
        await this.lecturerApi.getByMajor(params.majorId, {
          search: params.search,
          pageIndex: 1,
          pageSize: 200,
        })
      ).data,
  });

  protected readonly rows = computed(() => this.roles.value() ?? []);
  protected readonly orderOptions = computed(() => this.rows().map((_, i) => i + 1));
  protected readonly majorName = computed(() => this.major.value()?.majorNameTh ?? '');

  protected readonly breadcrumb = computed<BreadcrumbItem[]>(() => [
    { label: 'หลักสูตร', link: '/curriculums' },
    {
      label: 'วิชาเอก / สาขา',
      link: [
        '/curriculums',
        this.major.value()?.curriculumId ?? this.curriculumId() ?? '',
        'majors',
      ],
    },
    { label: 'อาจารย์' },
  ]);

  protected openAdd(): void {
    this.editingRole.set(null);
    this.dialogMode.set('choice');
  }

  protected openEditRole(role: LecturerMajorRole): void {
    this.editingRole.set(role);
    this.dialogMode.set('role');
  }

  protected onSaved(): void {
    this.roles.reload();
  }

  protected async reorder(item: LecturerMajorRole, value: string): Promise<void> {
    const newOrder = Number(value);
    if (newOrder === item.sortOrder || this.reorderingId() !== null) return;
    this.reorderingId.set(item.lecturerMajorRoleId);
    try {
      await this.lecturerApi.reorderRole(item.lecturerMajorRoleId, newOrder);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'จัดลำดับอาจารย์ไม่สำเร็จ'));
    } finally {
      this.reorderingId.set(null);
      this.roles.reload();
    }
  }

  protected async remove(item: LecturerMajorRole): Promise<void> {
    const ok = await this.confirm.confirm({
      message: `นำ ${item.lecturerNameTh} ออกจากวิชาเอกนี้หรือไม่?`,
      confirmText: 'นำออก',
    });
    if (!ok) return;
    try {
      await this.lecturerApi.removeRole(item.lecturerMajorRoleId);
      this.toast.success('นำอาจารย์ออกจากวิชาเอกแล้ว');
      this.roles.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'นำอาจารย์ออกไม่สำเร็จ'));
    }
  }
}
