import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  resource,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import { ShortCourseTransfer, TargetCourseOption } from '../../core/models';
import { ShortCourseTransferApi } from '../../core/services/transfer.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { debouncedSignal } from '../../core/utils/signals';
import { Modal } from '../../shared/ui/modal';

/** Add several normal courses a short course transfers to, or edit one existing transfer. */
@Component({
  selector: 'app-short-course-transfer-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Modal],
  templateUrl: './short-course-transfer-dialog.html',
})
export class ShortCourseTransferDialog {
  readonly open = model(false);
  readonly sourceCourseId = input.required<number>();
  readonly sourceLabel = input('');
  readonly editing = input<ShortCourseTransfer | null>(null);
  readonly saved = output<void>();

  private readonly api = inject(ShortCourseTransferApi);
  private readonly toast = inject(ToastService);

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  /** Create mode: targetCourseId → credits to transfer. */
  protected readonly selected = signal<Record<number, number>>({});
  protected readonly bulkStatus = signal('ACTIVE');
  protected readonly editTargetId = signal(0);
  protected readonly editCredits = signal(0);
  protected readonly editStatus = signal('ACTIVE');
  protected readonly saving = signal(false);
  protected readonly error = signal('');

  protected readonly options = resource({
    params: () =>
      this.open()
        ? {
            sourceCourseId: this.sourceCourseId(),
            search: this.searchTerm().trim() || undefined,
            onlyNotAdded: !this.editing(),
          }
        : undefined,
    loader: ({ params }) => this.api.getTargetCourseOptions(params),
  });

  protected readonly rows = computed(() => {
    const sel = this.selected();
    return (this.options.value() ?? []).map((o) => {
      const credits = sel[o.courseId];
      const isSelected = credits !== undefined;
      return {
        ...o,
        isSelected,
        credits: credits ?? o.credit,
        creditError: isSelected ? this.creditError(o, credits) : '',
      };
    });
  });

  protected readonly selectedCount = computed(() => Object.keys(this.selected()).length);
  protected readonly editTarget = computed(
    () => this.options.value()?.find((o) => o.courseId === this.editTargetId()) ?? null,
  );
  protected readonly editError = computed(() => {
    const target = this.editTarget();
    return target ? this.creditError(target, this.editCredits()) : '';
  });

  protected readonly canSave = computed(() => {
    if (this.saving()) return false;
    if (this.editing()) return !!this.editTarget() && !this.editError();
    return this.selectedCount() > 0 && this.rows().every((r) => !r.creditError);
  });

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const item = this.editing();
      untracked(() => {
        this.error.set('');
        this.selected.set({});
        this.bulkStatus.set('ACTIVE');
        this.search.set(item ? String(item.targetCourseCode ?? item.targetCourseId) : '');
        this.editTargetId.set(item?.targetCourseId ?? 0);
        this.editCredits.set(item?.transferCredits ?? 0);
        this.editStatus.set(item?.status ?? 'ACTIVE');
      });
    });
  }

  protected label(o: TargetCourseOption): string {
    return `${o.courseCode?.trim() || `#${o.courseId}`} - ${o.courseNameTh}`;
  }

  protected toggle(o: TargetCourseOption, checked: boolean): void {
    this.selected.update((current) => {
      const next = { ...current };
      if (checked) next[o.courseId] = o.credit;
      else delete next[o.courseId];
      return next;
    });
  }

  protected setCredits(courseId: number, value: string): void {
    this.selected.update((current) =>
      courseId in current ? { ...current, [courseId]: Number(value) } : current,
    );
  }

  protected selectAll(): void {
    this.selected.update((current) => {
      const next = { ...current };
      for (const o of this.options.value() ?? []) next[o.courseId] ??= o.credit;
      return next;
    });
  }

  protected clearSelection(): void {
    this.selected.set({});
  }

  protected changeEditTarget(value: unknown): void {
    this.editTargetId.set(Number(value));
    this.editCredits.set(this.editTarget()?.credit ?? 0);
  }

  protected async save(): Promise<void> {
    if (!this.canSave()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      const editing = this.editing();
      if (editing) {
        await this.api.update(editing.shortCourseTransferId, {
          sourceCourseId: this.sourceCourseId(),
          targetCourseId: this.editTargetId(),
          transferCredits: this.editCredits(),
          status: this.editStatus(),
        });
        this.toast.success('แก้ไขการเทียบโอนแล้ว');
      } else {
        const result = await this.api.createBulk({
          sourceCourseId: this.sourceCourseId(),
          items: Object.entries(this.selected()).map(([id, credits]) => ({
            targetCourseId: Number(id),
            transferCredits: credits,
            status: this.bulkStatus(),
          })),
        });
        if (result.errors.length && result.createdCount === 0) {
          this.error.set(result.errors.join('\n'));
          return;
        }
        this.toast.success(
          `เพิ่ม ${result.createdCount} รายการ${result.skippedCount ? ` · ข้าม ${result.skippedCount}` : ''}`,
        );
        if (result.errors.length) this.toast.error(result.errors.join(' / '));
      }
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      this.error.set(getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ กรุณาตรวจสอบข้อมูลอีกครั้ง'));
    } finally {
      this.saving.set(false);
    }
  }

  private creditError(o: TargetCourseOption, credits: number): string {
    if (!Number.isFinite(credits) || credits <= 0) return 'หน่วยกิตที่เทียบได้ต้องมากกว่า 0';
    if (credits > o.credit) return `หน่วยกิตที่เทียบได้ห้ามเกิน ${o.credit}`;
    return '';
  }
}
