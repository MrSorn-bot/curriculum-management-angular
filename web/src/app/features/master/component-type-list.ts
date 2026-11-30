import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  resource,
  signal,
} from '@angular/core';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';

import { ComponentType } from '../../core/models';
import { ComponentTypeApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { fetchAllPages } from '../../core/utils/files';
import { debouncedSignal } from '../../core/utils/signals';
import { FieldError } from '../../shared/ui/field-error';
import { Icon } from '../../shared/ui/icon';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

@Component({
  selector: 'app-component-type-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule, FORM_A11Y, RouterLink, FieldError, Icon, Modal],
  templateUrl: './component-type-list.html',
})
export class ComponentTypeList {
  private readonly api = inject(ComponentTypeApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  protected readonly search = signal('');
  private readonly searchTerm = debouncedSignal(this.search);
  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<ComponentType | null>(null);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  private readonly totalCount = signal(0);

  protected readonly form = inject(NonNullableFormBuilder).group({
    componentTypeNameTh: ['', [Validators.required, Validators.maxLength(255)]],
    sortOrder: [1],
    isCopyAllowed: [false],
    isFreeElective: [false],
  });

  protected readonly items = resource({
    params: () => this.searchTerm().trim() || null,
    loader: async ({ params }) =>
      fetchAllPages((pageIndex) => this.api.getAll({ search: params, pageIndex, pageSize: 100 })),
  });

  protected readonly orderOptions = computed(() =>
    Array.from({ length: this.totalCount() }, (_, i) => i + 1),
  );

  protected async openDialog(item: ComponentType | null): Promise<void> {
    try {
      // Order choices must span every type, not just the filtered page.
      const all = await this.api.getAll({ pageIndex: 1, pageSize: 1 });
      this.totalCount.set(all.totalCount);
    } catch (error) {
      console.error('Could not count component types for ordering', error);
    }
    this.editing.set(item);
    this.submitted.set(false);
    this.form.reset({
      componentTypeNameTh: item?.componentTypeNameTh ?? '',
      sortOrder: item?.sortOrder ?? 1,
      isCopyAllowed: item?.isCopyAllowed ?? false,
      isFreeElective: item?.isFreeElective ?? false,
    });
    this.dialogOpen.set(true);
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) return;
    const v = this.form.getRawValue();
    const payload = {
      componentTypeNameTh: v.componentTypeNameTh.trim(),
      isCopyAllowed: v.isCopyAllowed,
      isFreeElective: v.isFreeElective,
    };
    this.saving.set(true);
    try {
      const editing = this.editing();
      if (editing) {
        await this.api.update(editing.componentTypeId, payload);
        if (Number(v.sortOrder) !== editing.sortOrder)
          await this.api.reorder(editing.componentTypeId, Number(v.sortOrder));
      } else {
        await this.api.create(payload);
      }
      this.toast.success('บันทึกหมวดวิชาแล้ว');
      this.dialogOpen.set(false);
      this.items.reload();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async remove(item: ComponentType): Promise<void> {
    const ok = await this.confirm.confirm({
      message: `ต้องการลบหมวดวิชา “${item.componentTypeNameTh}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      await this.api.remove(item.componentTypeId);
      this.toast.success('ลบหมวดวิชาแล้ว');
      this.items.reload();
    } catch (error) {
      this.toast.error(
        getApiErrorMessage(error, 'ลบข้อมูลไม่สำเร็จ อาจมีโครงสร้างหลักสูตรใช้งานหมวดวิชานี้อยู่'),
      );
    }
  }
}
