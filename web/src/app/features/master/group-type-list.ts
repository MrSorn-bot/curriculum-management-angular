import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { GroupType } from '../../core/models';
import { ComponentTypeApi, GroupTypeApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { debouncedSignal, toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { Breadcrumb } from '../../shared/ui/breadcrumb';
import { FieldError } from '../../shared/ui/field-error';
import { Icon } from '../../shared/ui/icon';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

@Component({
  selector: 'app-group-type-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    FORM_A11Y,
    BackButton,
    Breadcrumb,
    FieldError,
    Icon,
    Modal,
  ],
  templateUrl: './group-type-list.html',
})
export class GroupTypeList {
  readonly componentTypeId = input<string>();

  private readonly api = inject(GroupTypeApi);
  private readonly typeApi = inject(ComponentTypeApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  protected readonly ctxTypeId = computed(() => toNumberOrNull(this.componentTypeId()));
  protected readonly filterTypeId = linkedSignal<number | null>(() => this.ctxTypeId());
  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<GroupType | null>(null);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly toNumber = toNumberOrNull;

  protected readonly form = inject(NonNullableFormBuilder).group({
    componentTypeId: [0, Validators.min(1)],
    groupTypeNameTh: ['', [Validators.required, Validators.maxLength(255)]],
    sortOrder: [1],
    isCopyAllowed: [false],
    isCore: [false],
  });

  protected readonly componentTypes = resource({
    loader: async () => (await this.typeApi.getAll({ pageIndex: 1, pageSize: 200 })).data,
  });

  protected readonly items = resource({
    params: () => ({
      componentTypeId: this.ctxTypeId() ?? this.filterTypeId(),
      search: this.searchTerm().trim() || null,
    }),
    loader: async ({ params }) =>
      (await this.api.getAll({ ...params, pageIndex: 1, pageSize: 500 })).data,
  });

  protected readonly contextType = computed(
    () => this.componentTypes.value()?.find((t) => t.componentTypeId === this.ctxTypeId()) ?? null,
  );

  private readonly formTypeId = toSignal(this.form.controls.componentTypeId.valueChanges, {
    initialValue: 0,
  });
  protected readonly formType = computed(
    () =>
      this.componentTypes.value()?.find((t) => t.componentTypeId === Number(this.formTypeId())) ??
      null,
  );
  protected readonly orderOptions = computed(() => {
    const count = (this.items.value() ?? []).filter(
      (g) => g.componentTypeId === Number(this.formTypeId()),
    ).length;
    return Array.from({ length: Math.max(count, 1) }, (_, i) => i + 1);
  });

  protected openDialog(item: GroupType | null): void {
    this.editing.set(item);
    this.submitted.set(false);
    this.form.reset({
      componentTypeId: item?.componentTypeId ?? this.ctxTypeId() ?? this.filterTypeId() ?? 0,
      groupTypeNameTh: item?.groupTypeNameTh ?? '',
      sortOrder: item?.sortOrder ?? 1,
      isCopyAllowed: item?.isCopyAllowed ?? false,
      isCore: item?.isCore ?? false,
    });
    this.dialogOpen.set(true);
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) return;
    const v = this.form.getRawValue();
    const editing = this.editing();
    const name = v.groupTypeNameTh.trim();
    const duplicate = (this.items.value() ?? []).some(
      (g) =>
        g.componentTypeId === Number(v.componentTypeId) &&
        g.groupTypeNameTh.trim() === name &&
        g.groupTypeId !== editing?.groupTypeId,
    );
    if (duplicate) {
      this.toast.error('ชื่อกลุ่มวิชานี้มีอยู่แล้วในหมวดวิชานี้');
      return;
    }
    const payload = {
      componentTypeId: Number(v.componentTypeId),
      groupTypeNameTh: name,
      isCopyAllowed: v.isCopyAllowed,
      isCore: v.isCore,
    };
    this.saving.set(true);
    try {
      if (editing) {
        await this.api.update(editing.groupTypeId, payload);
        if (Number(v.sortOrder) !== editing.sortOrder)
          await this.api.reorder(editing.groupTypeId, Number(v.sortOrder));
      } else {
        await this.api.create(payload);
      }
      this.toast.success('บันทึกกลุ่มวิชาแล้ว');
      this.dialogOpen.set(false);
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลประเภทกลุ่มวิชาไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async remove(item: GroupType): Promise<void> {
    const ok = await this.confirm.confirm({
      message: `ต้องการลบกลุ่มวิชา “${item.groupTypeNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(item.groupTypeId);
      this.toast.success('ลบกลุ่มวิชาแล้ว');
      this.items.reload();
    } catch (error) {
      this.toast.error(
        getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีกลุ่มวิชานี้ถูกใช้งานอยู่ในโครงสร้างหลักสูตร'),
      );
    }
  }
}
