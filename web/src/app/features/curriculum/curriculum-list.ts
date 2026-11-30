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
import { Curriculum, DegreeLevel } from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { DEGREE_LEVELS, degreeLevelLabel, formatThaiDate } from '../../core/utils/labels';
import { debouncedSignal } from '../../core/utils/signals';
import { Icon } from '../../shared/ui/icon';
import { PdfActions } from '../../shared/ui/pdf-actions';
import { CurriculumFormDialog } from './curriculum-form-dialog';

@Component({
  selector: 'app-curriculum-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, PdfActions, CurriculumFormDialog],
  templateUrl: './curriculum-list.html',
})
export class CurriculumList {
  private readonly api = inject(CurriculumApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly degreeLevels = DEGREE_LEVELS;
  protected readonly degreeLevelLabel = degreeLevelLabel;
  protected readonly formatDate = formatThaiDate;

  protected readonly search = signal('');
  protected readonly degreeLevel = signal<DegreeLevel | ''>('');
  private readonly searchTerm = debouncedSignal(this.search);

  protected readonly filters = computed(() => ({
    search: this.searchTerm().trim() || null,
    degreeLevel: this.degreeLevel() || null,
  }));

  protected readonly curriculums = resource({
    params: () => this.filters(),
    loader: ({ params }) => this.api.getAll({ ...params, pageIndex: 1, pageSize: 100 }),
  });

  protected readonly rows = computed(() => this.curriculums.value()?.data ?? []);
  protected readonly loadError = computed(() =>
    this.curriculums.error()
      ? getApiErrorMessage(this.curriculums.error(), 'โหลดข้อมูลหลักสูตรไม่สำเร็จ')
      : '',
  );

  protected readonly formOpen = signal(false);
  protected readonly editing = signal<Curriculum | null>(null);

  protected openCreate(): void {
    this.editing.set(null);
    this.formOpen.set(true);
  }

  protected openEdit(item: Curriculum): void {
    this.editing.set(item);
    this.formOpen.set(true);
  }

  protected onSaved(): void {
    this.curriculums.reload();
  }

  protected async remove(item: Curriculum): Promise<void> {
    const ok = await this.confirm.confirm({
      title: 'ลบหลักสูตร',
      message: `ต้องการลบหลักสูตร “${item.curriculumNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(item.curriculumId);
      this.toast.success('ลบหลักสูตรแล้ว');
      this.curriculums.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีข้อมูลอื่นใช้งานหลักสูตรนี้อยู่'));
    }
  }
}
