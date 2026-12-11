import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

import { SyncComponentGroupResult, SyncCurriculum } from '../../core/models';
import { ComponentGroupApi } from '../../core/services/component-group.service';
import { ComponentTypeApi } from '../../core/services/master-data.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb } from '../../shared/ui/breadcrumb';

/** The original app always seeds synced groups with 6 minimum credits. */
const DEFAULT_MIN_CREDITS = 6;

@Component({
  selector: 'app-component-group-sync',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, BackButton, Breadcrumb],
  templateUrl: './component-group-sync.html',
})
export class ComponentGroupSync {
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly typeApi = inject(ComponentTypeApi);

  protected readonly defaultCredits = DEFAULT_MIN_CREDITS;
  protected readonly componentTypeId = signal<number | null>(null);
  protected readonly selectedMajorIds = signal<ReadonlySet<number>>(new Set());
  protected readonly overwrite = signal(false);
  protected readonly syncing = signal(false);
  protected readonly result = signal<SyncComponentGroupResult | null>(null);
  protected readonly syncError = signal('');

  protected readonly componentTypes = resource({
    loader: async () => (await this.typeApi.getAll({ pageIndex: 1, pageSize: 500 })).data,
  });

  protected readonly preview = resource({
    params: () => this.componentTypeId() ?? undefined,
    loader: ({ params }) => this.groupApi.getSyncPreview(params),
  });

  protected readonly previewError = computed(() =>
    this.preview.error() ? getApiErrorMessage(this.preview.error(), 'โหลดข้อมูลสำหรับซิงก์ไม่สำเร็จ') : '',
  );

  private readonly allMajorIds = computed(
    () => this.preview.value()?.curriculums.flatMap((c) => c.majors.map((m) => m.majorId)) ?? [],
  );

  protected readonly curriculums = computed(() => {
    const selected = this.selectedMajorIds();
    return (this.preview.value()?.curriculums ?? []).map((c) => {
      const count = c.majors.filter((m) => selected.has(m.majorId)).length;
      return {
        ...c,
        checked: c.majors.length > 0 && count === c.majors.length,
        indeterminate: count > 0 && count < c.majors.length,
      };
    });
  });

  protected readonly allSelected = computed(
    () =>
      this.allMajorIds().length > 0 &&
      this.allMajorIds().every((id) => this.selectedMajorIds().has(id)),
  );
  protected readonly maxItems = computed(
    () => this.selectedMajorIds().size * (this.preview.value()?.groupTypes.length ?? 0),
  );

  protected selectType(value: unknown): void {
    this.componentTypeId.set(toNumberOrNull(value));
    this.selectedMajorIds.set(new Set());
    this.result.set(null);
    this.syncError.set('');
  }

  protected isSelected(majorId: number): boolean {
    return this.selectedMajorIds().has(majorId);
  }

  protected toggleMajor(majorId: number, checked: boolean): void {
    this.selectedMajorIds.update((current) => {
      const next = new Set(current);
      if (checked) next.add(majorId);
      else next.delete(majorId);
      return next;
    });
  }

  protected toggleCurriculum(curriculum: SyncCurriculum, checked: boolean): void {
    this.selectedMajorIds.update((current) => {
      const next = new Set(current);
      for (const m of curriculum.majors) {
        if (checked) next.add(m.majorId);
        else next.delete(m.majorId);
      }
      return next;
    });
  }

  protected selectAll(): void {
    this.selectedMajorIds.set(new Set(this.allMajorIds()));
  }

  protected clearAll(): void {
    this.selectedMajorIds.set(new Set());
  }

  protected async sync(): Promise<void> {
    const preview = this.preview.value();
    if (!preview || this.selectedMajorIds().size === 0) {
      this.syncError.set('กรุณาเลือกหมวดวิชาและสาขาที่ต้องการซิงก์');
      return;
    }
    this.syncing.set(true);
    this.syncError.set('');
    this.result.set(null);
    try {
      this.result.set(
        await this.groupApi.sync({
          majorIds: [...this.selectedMajorIds()],
          groupTypes: preview.groupTypes.map((g) => ({
            groupTypeId: g.groupTypeId,
            minCredits: DEFAULT_MIN_CREDITS,
          })),
          overwriteExisting: this.overwrite(),
        }),
      );
    } catch (error) {
      this.syncError.set(getApiErrorMessage(error, 'ซิงก์กลุ่มวิชาไม่สำเร็จ'));
    } finally {
      this.syncing.set(false);
    }
  }
}
