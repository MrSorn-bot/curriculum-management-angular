import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router } from '@angular/router';

import { ComponentGroup, GroupType, Major } from '../../core/models';
import { NavigationHistory } from '../../core/navigation/navigation-history';
import { ComponentGroupApi } from '../../core/services/component-group.service';
import { MajorApi } from '../../core/services/major.service';
import { GroupTypeApi } from '../../core/services/master-data.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { FieldError } from '../../shared/ui/field-error';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

function normalize(value: unknown): string {
  return String(value ?? '')
    .trim()
    .toLocaleLowerCase('th')
    .replace(/\s+/g, ' ');
}

@Component({
  selector: 'app-component-group-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule, FORM_A11Y, BackButton, FieldError],
  templateUrl: './component-group-form.html',
})
export class ComponentGroupForm implements OnInit {
  readonly componentGroupId = input<string>();
  /** Route param (`/majors/:majorId/component-groups/create`) or `?majorId=`. */
  readonly majorId = input<string>();
  readonly componentTypeId = input<string>();

  private readonly router = inject(Router);
  private readonly history = inject(NavigationHistory);
  private readonly groupApi = inject(ComponentGroupApi);
  private readonly groupTypeApi = inject(GroupTypeApi);
  private readonly majorApi = inject(MajorApi);
  private readonly toast = inject(ToastService);

  protected readonly editId = computed(() => toNumberOrNull(this.componentGroupId()));
  protected readonly fixedTypeId = computed(() => toNumberOrNull(this.componentTypeId()));

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly major = signal<Major | null>(null);
  protected readonly groupTypes = signal<GroupType[]>([]);
  protected readonly existing = signal<ComponentGroup[]>([]);
  private readonly originalGroupTypeId = signal<number | null>(null);
  private currentMajorId = 0;

  protected readonly typeFilter = signal<number | null>(null);
  protected readonly search = signal('');
  protected readonly selectedOnly = signal(false);
  /** Create mode: groupTypeId → minimum credits. */
  protected readonly selected = signal<Record<number, number>>({});

  protected readonly editForm = inject(NonNullableFormBuilder).group({
    groupTypeId: [0, Validators.min(1)],
    minCredits: [0, [Validators.required, Validators.min(0)]],
  });

  protected readonly componentTypes = computed(() => {
    const map = new Map<number, string>();
    for (const g of this.groupTypes()) map.set(g.componentTypeId, g.componentTypeNameTh);
    return [...map.entries()]
      .map(([componentTypeId, componentTypeNameTh]) => ({ componentTypeId, componentTypeNameTh }))
      .sort((a, b) => a.componentTypeId - b.componentTypeId);
  });

  protected readonly fixedTypeName = computed(
    () =>
      this.componentTypes().find((t) => t.componentTypeId === this.fixedTypeId())
        ?.componentTypeNameTh ?? null,
  );

  private readonly existingIds = computed(() => new Set(this.existing().map((g) => g.groupTypeId)));

  protected readonly visibleGroupTypes = computed(() => {
    const keyword = normalize(this.search());
    const selected = this.selected();
    const typeId = this.typeFilter();
    return this.groupTypes()
      .filter((g) => {
        if (this.selectedOnly()) return g.groupTypeId in selected;
        return typeId === null || g.componentTypeId === typeId;
      })
      .filter(
        (g) =>
          !keyword || normalize(`${g.groupTypeNameTh} ${g.componentTypeNameTh}`).includes(keyword),
      )
      .map((g) => ({
        ...g,
        isExisting: this.isExisting(g.groupTypeId),
        isSelected: g.groupTypeId in selected,
        minCredits: selected[g.groupTypeId] ?? 0,
      }));
  });

  protected readonly selectedCount = computed(() => Object.keys(this.selected()).length);

  protected readonly editOptions = computed(() => {
    const typeId = this.typeFilter();
    return this.groupTypes().filter((g) => typeId === null || g.componentTypeId === typeId);
  });

  async ngOnInit(): Promise<void> {
    this.typeFilter.set(this.fixedTypeId());
    try {
      this.groupTypes.set((await this.groupTypeApi.getAll({ pageIndex: 1, pageSize: 500 })).data);
      const id = this.editId();
      if (id) {
        const group = await this.groupApi.getById(id);
        this.currentMajorId = group.majorId;
        this.originalGroupTypeId.set(group.groupTypeId);
        this.editForm.reset({ groupTypeId: group.groupTypeId, minCredits: group.minCredits });
        this.typeFilter.set(group.componentTypeId);
      } else {
        const majorId = toNumberOrNull(this.majorId());
        if (!majorId) {
          this.toast.error('ไม่พบสาขาวิชา กรุณาเลือกสาขาวิชาก่อนเลือกกลุ่มในหลักสูตร');
          await this.router.navigate(['/curriculums']);
          return;
        }
        this.currentMajorId = majorId;
      }
      const [major, existing] = await Promise.all([
        this.majorApi.getById(this.currentMajorId),
        this.groupApi.getAll({ majorId: this.currentMajorId, pageIndex: 1, pageSize: 500 }),
      ]);
      this.major.set(major);
      this.existing.set(existing.data);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถโหลดข้อมูลกลุ่มวิชาได้'));
    } finally {
      this.loading.set(false);
    }
  }

  protected isExisting(groupTypeId: number): boolean {
    if (this.editId() && groupTypeId === this.originalGroupTypeId()) return false;
    return this.existingIds().has(groupTypeId);
  }

  protected setTypeFilter(value: unknown): void {
    this.typeFilter.set(toNumberOrNull(value));
    if (this.editId()) {
      const current = this.groupTypes().find(
        (g) => g.groupTypeId === this.editForm.controls.groupTypeId.value,
      );
      if (current && this.typeFilter() !== null && current.componentTypeId !== this.typeFilter()) {
        this.editForm.controls.groupTypeId.setValue(0);
      }
    }
  }

  protected toggle(groupTypeId: number, checked: boolean): void {
    if (this.isExisting(groupTypeId)) return;
    this.selected.update((current) => {
      const next = { ...current };
      if (checked) next[groupTypeId] ??= 0;
      else delete next[groupTypeId];
      return next;
    });
  }

  protected setCredits(groupTypeId: number, value: string): void {
    this.selected.update((current) =>
      groupTypeId in current ? { ...current, [groupTypeId]: Number(value) } : current,
    );
  }

  protected selectAllVisible(): void {
    this.selected.update((current) => {
      const next = { ...current };
      for (const g of this.visibleGroupTypes()) if (!g.isExisting) next[g.groupTypeId] ??= 0;
      return next;
    });
  }

  protected clearSelection(): void {
    this.selected.set({});
    this.selectedOnly.set(false);
  }

  protected clearFilters(): void {
    this.typeFilter.set(this.fixedTypeId());
    this.search.set('');
    this.selectedOnly.set(false);
  }

  /** The major's groups (or categories): where "ย้อนกลับ" goes when the form was opened directly. */
  protected readonly backLink = computed(() => {
    const majorId = this.major()?.majorId ?? toNumberOrNull(this.majorId());
    const typeId = this.fixedTypeId();
    if (majorId && typeId) return ['/majors', majorId, 'component-types', typeId, 'groups'];
    if (majorId) return ['/majors', majorId, 'component-types'];
    return ['/curriculums'];
  });

  /** Cancel and after-save: back to the page the form was opened from. */
  protected async back(): Promise<void> {
    await this.history.back(this.router.createUrlTree(this.backLink()));
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.saving() || !this.currentMajorId) return;
    if (this.editId()) await this.saveEdit();
    else await this.saveMany();
  }

  private async saveEdit(): Promise<void> {
    if (this.editForm.invalid) return;
    const v = this.editForm.getRawValue();
    if (this.isExisting(v.groupTypeId)) {
      this.toast.error('กลุ่มวิชานี้มีอยู่ในสาขาแล้ว');
      return;
    }
    this.saving.set(true);
    try {
      await this.groupApi.update(this.editId() ?? 0, {
        majorId: this.currentMajorId,
        groupTypeId: Number(v.groupTypeId),
        minCredits: Number(v.minCredits),
      });
      this.toast.success('บันทึกกลุ่มวิชาสำเร็จ');
      await this.back();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกกลุ่มวิชาไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  private async saveMany(): Promise<void> {
    const entries = Object.entries(this.selected()).map(([id, minCredits]) => ({
      groupTypeId: Number(id),
      minCredits: Number(minCredits),
      name:
        this.groupTypes().find((g) => g.groupTypeId === Number(id))?.groupTypeNameTh ?? `#${id}`,
    }));
    if (!entries.length) {
      this.toast.error('กรุณาเลือกกลุ่มวิชาอย่างน้อย 1 กลุ่ม');
      return;
    }
    const invalid = entries.find((e) => !Number.isFinite(e.minCredits) || e.minCredits < 0);
    if (invalid) {
      this.toast.error(`หน่วยกิตขั้นต่ำของ "${invalid.name}" ไม่ถูกต้อง`);
      return;
    }

    this.saving.set(true);
    let created = 0;
    const failures: string[] = [];
    try {
      // One request per group so a single duplicate does not reject the whole batch.
      for (const entry of entries) {
        try {
          await this.groupApi.create({
            majorId: this.currentMajorId,
            groupTypeId: entry.groupTypeId,
            minCredits: entry.minCredits,
          });
          created += 1;
        } catch (error) {
          failures.push(`"${entry.name}": ${getApiErrorMessage(error, 'บันทึกไม่สำเร็จ')}`);
        }
      }
      if (failures.length) {
        const existing = await this.groupApi.getAll({
          majorId: this.currentMajorId,
          pageIndex: 1,
          pageSize: 500,
        });
        this.existing.set(existing.data);
        this.selected.update((current) =>
          Object.fromEntries(
            Object.entries(current).filter(([id]) => !this.existingIds().has(Number(id))),
          ),
        );
        this.toast.error(
          created
            ? `เพิ่มสำเร็จ ${created} กลุ่ม แต่มีรายการที่ไม่สำเร็จ: ${failures.join(' / ')}`
            : failures.join(' / '),
        );
        return;
      }
      this.toast.success(`เลือกกลุ่มเข้าหลักสูตรสำเร็จ ${created} กลุ่ม`);
      await this.back();
    } finally {
      this.saving.set(false);
    }
  }
}
