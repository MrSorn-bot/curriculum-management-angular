import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import {
  CurriculumCourseOption,
  CurriculumTransfer,
  CurriculumTransferCoursePair,
} from '../../core/models';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { Icon } from '../../shared/ui/icon';
import { Modal } from '../../shared/ui/modal';

type Side = 'old' | 'new';
type MatchReason = 'SAME_COURSE' | 'SAME_CODE' | 'SAME_NAME';

interface Suggestion {
  key: string;
  oldCourse: CurriculumCourseOption;
  newCourse: CurriculumCourseOption;
  reason: MatchReason;
}

const REASON_LABEL: Record<MatchReason, string> = {
  SAME_COURSE: 'วิชาเดียวกัน',
  SAME_CODE: 'รหัสวิชาตรงกัน',
  SAME_NAME: 'ชื่อวิชาตรงกัน',
};

const squash = (v: string | null | undefined) => (v ?? '').replace(/\s+/g, '').toLowerCase();

function matches(course: CurriculumCourseOption, keyword: string): boolean {
  const q = keyword.trim().toLowerCase();
  return (
    !q ||
    [course.courseCode, course.courseNameTh, course.courseNameEn].some((v) =>
      v?.toLowerCase().includes(q),
    )
  );
}

@Component({
  selector: 'app-course-pair-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Modal, Icon],
  templateUrl: './course-pair-dialog.html',
})
export class CoursePairDialog {
  readonly open = model(false);
  readonly transfer = input<CurriculumTransfer | null>(null);
  readonly canManage = input(false);
  readonly changed = output<number>();

  private readonly api = inject(CurriculumTransferApi);
  private readonly confirm = inject(ConfirmService);

  protected readonly reasonLabel = REASON_LABEL;
  protected readonly sides: readonly Side[] = ['old', 'new'];

  protected readonly pairs = signal<CurriculumTransferCoursePair[]>([]);
  private readonly oldCourses = signal<CurriculumCourseOption[]>([]);
  private readonly newCourses = signal<CurriculumCourseOption[]>([]);
  protected readonly search = signal<Record<Side, string>>({ old: '', new: '' });
  protected readonly selected = signal<Record<Side, number | null>>({ old: null, new: null });
  protected readonly note = signal('');
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly autoOpen = signal(false);
  protected readonly checkedKeys = signal<ReadonlySet<string>>(new Set());
  private dragging: { side: Side; courseId: number } | null = null;
  protected readonly dropTarget = signal<number | null>(null);

  protected readonly heading = computed(() => {
    const t = this.transfer();
    return t
      ? `เทียบรายวิชา: ${t.oldCurriculumCode} (${t.oldCurriculumYear}) → ${t.newCurriculumCode} (${t.newCurriculumYear})`
      : 'เทียบรายวิชา';
  });

  private readonly pairedIds = computed(() => ({
    old: new Set(this.pairs().map((p) => p.oldCourseId)),
    new: new Set(this.pairs().map((p) => p.newCourseId)),
  }));

  protected readonly lists = computed(() => {
    const s = this.search();
    const sel = this.selected();
    const paired = this.pairedIds();
    const build = (side: Side, list: CurriculumCourseOption[]) =>
      list
        .filter((c) => matches(c, s[side]))
        .map((c) => ({
          ...c,
          isSelected: sel[side] === c.courseId,
          isPaired: paired[side].has(c.courseId),
        }));
    return { old: build('old', this.oldCourses()), new: build('new', this.newCourses()) };
  });

  protected readonly selectedOld = computed(
    () => this.oldCourses().find((c) => c.courseId === this.selected().old) ?? null,
  );
  protected readonly selectedNew = computed(
    () => this.newCourses().find((c) => c.courseId === this.selected().new) ?? null,
  );
  protected readonly isDuplicate = computed(() =>
    this.pairs().some(
      (p) => p.oldCourseId === this.selected().old && p.newCourseId === this.selected().new,
    ),
  );
  protected readonly canAdd = computed(
    () => !!this.selectedOld() && !!this.selectedNew() && !this.isDuplicate() && !this.saving(),
  );

  /** Same course, then same code, then same Thai name; already-paired old courses are skipped. */
  protected readonly suggestions = computed<Suggestion[]>(() => {
    const newCourses = this.newCourses();
    const result: Suggestion[] = [];
    for (const oldCourse of this.oldCourses()) {
      if (this.pairedIds().old.has(oldCourse.courseId)) continue;
      const code = squash(oldCourse.courseCode);
      const name = squash(oldCourse.courseNameTh);
      let match: { course: CurriculumCourseOption; reason: MatchReason } | null = null;
      const same = newCourses.find((c) => c.courseId === oldCourse.courseId);
      if (same) match = { course: same, reason: 'SAME_COURSE' };
      if (!match && code) {
        const byCode = newCourses.find((c) => squash(c.courseCode) === code);
        if (byCode) match = { course: byCode, reason: 'SAME_CODE' };
      }
      if (!match && name) {
        const byName = newCourses.find((c) => squash(c.courseNameTh) === name);
        if (byName) match = { course: byName, reason: 'SAME_NAME' };
      }
      if (match) {
        result.push({
          key: `${oldCourse.courseId}-${match.course.courseId}`,
          oldCourse,
          newCourse: match.course,
          reason: match.reason,
        });
      }
    }
    return result;
  });

  protected readonly allChecked = computed(
    () =>
      this.suggestions().length > 0 &&
      this.suggestions().every((s) => this.checkedKeys().has(s.key)),
  );

  constructor() {
    effect(() => {
      const t = this.transfer();
      if (!this.open() || !t) return;
      untracked(() => void this.load(t));
    });
  }

  protected setSearch(side: Side, value: string): void {
    this.search.update((s) => ({ ...s, [side]: value }));
  }

  protected pick(side: Side, courseId: number): void {
    this.selected.update((s) => ({ ...s, [side]: courseId }));
  }

  protected openAuto(): void {
    this.checkedKeys.set(new Set(this.suggestions().map((s) => s.key)));
    this.autoOpen.set(true);
  }

  protected toggleKey(key: string): void {
    this.checkedKeys.update((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  protected toggleAll(): void {
    this.checkedKeys.set(
      this.allChecked() ? new Set() : new Set(this.suggestions().map((s) => s.key)),
    );
  }

  protected onDragStart(event: DragEvent, side: Side, courseId: number): void {
    this.dragging = { side, courseId };
    event.dataTransfer?.setData('text/plain', String(courseId));
  }

  protected onDragOver(event: DragEvent, side: Side, courseId: number): void {
    if (!this.dragging || this.dragging.side === side) return;
    event.preventDefault();
    this.dropTarget.set(courseId);
  }

  protected async onDrop(side: Side, courseId: number): Promise<void> {
    const source = this.dragging;
    this.dragging = null;
    this.dropTarget.set(null);
    if (!source || source.side === side) return;
    this.selected.set(
      side === 'old'
        ? { old: courseId, new: source.courseId }
        : { old: source.courseId, new: courseId },
    );
    if (!this.isDuplicate()) await this.addPair();
  }

  protected onDragEnd(): void {
    this.dragging = null;
    this.dropTarget.set(null);
  }

  protected async addSuggested(): Promise<void> {
    const t = this.transfer();
    const chosen = this.suggestions().filter((s) => this.checkedKeys().has(s.key));
    if (!t || !chosen.length) return;
    await this.mutate(async () => {
      this.pairs.set(
        await this.api.addCoursePairs(
          t.curriculumTransferId,
          chosen.map((s) => ({
            oldCourseId: s.oldCourse.courseId,
            newCourseId: s.newCourse.courseId,
            note: `จับคู่อัตโนมัติ: ${REASON_LABEL[s.reason]}`,
          })),
        ),
      );
      this.autoOpen.set(false);
    }, 'จับคู่รายวิชาอัตโนมัติไม่สำเร็จ');
  }

  protected async addPair(): Promise<void> {
    const t = this.transfer();
    const { old: oldCourseId, new: newCourseId } = this.selected();
    if (!t || !oldCourseId || !newCourseId) return;
    await this.mutate(async () => {
      this.pairs.set(
        await this.api.addCoursePair(t.curriculumTransferId, {
          oldCourseId,
          newCourseId,
          note: this.note().trim() || null,
        }),
      );
      this.selected.set({ old: null, new: null });
      this.note.set('');
    }, 'จับคู่รายวิชาไม่สำเร็จ');
  }

  protected async removePair(pair: CurriculumTransferCoursePair): Promise<void> {
    const t = this.transfer();
    if (!t) return;
    const ok = await this.confirm.confirm({
      message: `ต้องการลบคู่รายวิชา “${pair.oldCourseCode ?? ''} ${pair.oldCourseNameTh}” ↔ “${pair.newCourseCode ?? ''} ${pair.newCourseNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    await this.mutate(async () => {
      await this.api.removeCoursePair(t.curriculumTransferId, pair.curriculumTransferCourseId);
      this.pairs.update((list) =>
        list.filter((p) => p.curriculumTransferCourseId !== pair.curriculumTransferCourseId),
      );
    }, 'ลบคู่รายวิชาไม่สำเร็จ');
  }

  private async mutate(action: () => Promise<void>, fallback: string): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await action();
      this.changed.emit(this.pairs().length);
    } catch (error) {
      this.error.set(getApiErrorMessage(error, fallback));
    } finally {
      this.saving.set(false);
    }
  }

  private async load(t: CurriculumTransfer): Promise<void> {
    this.pairs.set([]);
    this.oldCourses.set([]);
    this.newCourses.set([]);
    this.search.set({ old: '', new: '' });
    this.selected.set({ old: null, new: null });
    this.note.set('');
    this.error.set('');
    this.autoOpen.set(false);
    this.loading.set(true);
    try {
      const [pairs, options] = await Promise.all([
        this.api.getCoursePairs(t.curriculumTransferId),
        this.canManage()
          ? this.api.getCourseOptions(t.curriculumTransferId)
          : Promise.resolve(null),
      ]);
      this.pairs.set(pairs);
      this.oldCourses.set(options?.oldCourses ?? []);
      this.newCourses.set(options?.newCourses ?? []);
    } catch (error) {
      this.error.set(getApiErrorMessage(error, 'โหลดข้อมูลการจับคู่รายวิชาไม่สำเร็จ'));
    } finally {
      this.loading.set(false);
    }
  }
}
