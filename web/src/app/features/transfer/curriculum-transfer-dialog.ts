import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import { Curriculum, CurriculumTransfer } from '../../core/models';
import { CurriculumTransferApi } from '../../core/services/transfer.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { MAX_PDF_SIZE_BYTES, isPdfFile } from '../../core/utils/files';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

const MAX_BATCH_BYTES = 100 * 1024 * 1024;

function differentCurriculums(group: AbstractControl): ValidationErrors | null {
  const oldId = Number(group.get('oldCurriculumId')?.value);
  const newId = Number(group.get('newCurriculumId')?.value);
  return oldId && newId && oldId === newId ? { sameCurriculum: true } : null;
}

@Component({
  selector: 'app-curriculum-transfer-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Modal, FieldError],
  template: `
    <app-modal
      [(open)]="open"
      [heading]="editing() ? 'แก้ไข / เพิ่มเอกสารการเทียบ' : 'เพิ่มเอกสารการเทียบหลักสูตร'"
      description="หนึ่งคู่หลักสูตรสามารถแนบ PDF ได้หลายไฟล์"
    >
      <form id="ct-form" class="space-y-4" [formGroup]="form" (ngSubmit)="save()" novalidate>
        <div>
          <label class="field-label" for="ct-old">หลักสูตรเก่า *</label>
          <select id="ct-old" class="input" formControlName="oldCurriculumId">
            <option [ngValue]="0">-- เลือกหลักสูตรเก่า --</option>
            @for (c of curriculums(); track c.curriculumId) {
              <option [ngValue]="c.curriculumId">
                {{ c.curriculumCode }} — {{ c.curriculumNameTh }} (พ.ศ. {{ c.curriculumYear }})
              </option>
            }
          </select>
          <app-field-error [control]="form.controls.oldCurriculumId" [submitted]="submitted()"
            >กรุณาเลือกหลักสูตรเก่า</app-field-error
          >
        </div>
        <div>
          <label class="field-label" for="ct-new">หลักสูตรใหม่ *</label>
          <select
            id="ct-new"
            class="input"
            formControlName="newCurriculumId"
            [invalidWhen]="form.hasError('sameCurriculum')"
          >
            <option [ngValue]="0">-- เลือกหลักสูตรใหม่ --</option>
            @for (c of curriculums(); track c.curriculumId) {
              <option [ngValue]="c.curriculumId">
                {{ c.curriculumCode }} — {{ c.curriculumNameTh }} (พ.ศ. {{ c.curriculumYear }})
              </option>
            }
          </select>
          <app-field-error [control]="form.controls.newCurriculumId" [submitted]="submitted()"
            >กรุณาเลือกหลักสูตรใหม่</app-field-error
          >
          @if (form.hasError('sameCurriculum')) {
            <p id="ct-new-error" class="field-error" role="alert">
              หลักสูตรเก่าและหลักสูตรใหม่ต้องเป็นคนละหลักสูตร
            </p>
          }
        </div>
        <div>
          <label class="field-label" for="ct-files"
            >เอกสารการเทียบหลักสูตร {{ editing() ? '(เพิ่มไฟล์ใหม่)' : '*' }}</label
          >
          <input
            id="ct-files"
            type="file"
            accept=".pdf,application/pdf"
            multiple
            class="text-sm"
            (change)="selectFiles($event)"
            [attr.aria-invalid]="fileError() ? 'true' : null"
            [attr.aria-describedby]="fileError() ? 'ct-files-hint ct-files-error' : 'ct-files-hint'"
          />
          <p id="ct-files-hint" class="mt-1 text-xs text-slate-500">
            PDF หลายไฟล์ · สูงสุด 50 MB ต่อไฟล์ และรวม 100 MB ต่อครั้ง
            @if (files().length) {
              · เลือก {{ files().length }} ไฟล์
            }
          </p>
          @if (fileError()) {
            <p id="ct-files-error" class="field-error" role="alert">{{ fileError() }}</p>
          }
        </div>
        <div>
          <label class="field-label" for="ct-status">สถานะ</label>
          <select id="ct-status" class="input" formControlName="status">
            <option value="ACTIVE">ใช้งาน</option>
            <option value="INACTIVE">ไม่ใช้งาน</option>
          </select>
        </div>
      </form>
      <ng-container modal-footer>
        <button
          type="button"
          class="btn btn-secondary"
          [disabled]="saving()"
          (click)="open.set(false)"
        >
          ยกเลิก
        </button>
        <button
          type="submit"
          form="ct-form"
          class="btn btn-primary"
          [attr.aria-disabled]="saving()"
        >
          {{ saving() ? 'กำลังบันทึก...' : 'บันทึก' }}
        </button>
      </ng-container>
    </app-modal>
  `,
})
export class CurriculumTransferDialog {
  readonly open = model(false);
  readonly editing = input<CurriculumTransfer | null>(null);
  readonly curriculums = input<Curriculum[]>([]);
  readonly saved = output<void>();

  private readonly api = inject(CurriculumTransferApi);
  private readonly toast = inject(ToastService);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      oldCurriculumId: [0, Validators.min(1)],
      newCurriculumId: [0, Validators.min(1)],
      status: ['ACTIVE'],
    },
    { validators: differentCurriculums },
  );
  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly files = signal<File[]>([]);
  protected readonly fileError = signal('');
  /** A row created in this dialog whose upload failed: keep editing it instead of creating twice. */
  private createdId: number | null = null;

  constructor() {
    effect(() => {
      if (!this.open()) return;
      const item = this.editing();
      untracked(() => {
        this.submitted.set(false);
        this.files.set([]);
        this.fileError.set('');
        this.createdId = null;
        this.form.reset({
          oldCurriculumId: item?.oldCurriculumId ?? 0,
          newCurriculumId: item?.newCurriculumId ?? 0,
          status: item?.status ?? 'ACTIVE',
        });
      });
    });
  }

  protected selectFiles(event: Event): void {
    const selected = Array.from((event.target as HTMLInputElement).files ?? []);
    this.fileError.set('');
    this.files.set([]);
    if (selected.some((f) => !isPdfFile(f))) this.fileError.set('รองรับเฉพาะไฟล์ PDF เท่านั้น');
    else if (selected.some((f) => f.size === 0)) this.fileError.set('ไฟล์ที่เลือกต้องไม่เป็นไฟล์ว่าง');
    else if (selected.some((f) => f.size > MAX_PDF_SIZE_BYTES))
      this.fileError.set('ไฟล์ PDF แต่ละไฟล์ต้องมีขนาดไม่เกิน 50 MB');
    else if (selected.reduce((t, f) => t + f.size, 0) > MAX_BATCH_BYTES)
      this.fileError.set('ขนาดไฟล์รวมต้องไม่เกิน 100 MB ต่อครั้ง');
    else this.files.set(selected);
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.fileError() || this.saving()) return;
    const existingId = this.editing()?.curriculumTransferId ?? this.createdId;
    if (!existingId && !this.files().length) {
      this.fileError.set('กรุณาแนบเอกสารการเทียบหลักสูตรอย่างน้อย 1 ไฟล์');
      return;
    }
    const v = this.form.getRawValue();
    const payload = {
      oldCurriculumId: Number(v.oldCurriculumId),
      newCurriculumId: Number(v.newCurriculumId),
      status: v.status,
    };
    this.saving.set(true);
    try {
      const id = existingId
        ? (await this.api.update(existingId, payload)).curriculumTransferId
        : (await this.api.create(payload)).curriculumTransferId;
      this.createdId = this.editing() ? null : id;
      if (this.files().length) await this.api.uploadFiles(id, this.files());
      this.toast.success('บันทึกเอกสารการเทียบแล้ว');
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ'));
      this.saved.emit();
    } finally {
      this.saving.set(false);
    }
  }
}
