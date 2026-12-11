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
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import {
  CreateCurriculumRequest,
  Curriculum,
  CurriculumType,
  DegreeLevel,
} from '../../core/models';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import {
  MAX_PDF_SIZE_BYTES,
  isPdfFile,
  splitStoredFilePaths,
  storedFileName,
} from '../../core/utils/files';
import { CURRICULUM_TYPES, DEGREE_LEVELS } from '../../core/utils/labels';
import { DocumentViewer } from '../../shared/ui/document-viewer';
import { FieldError } from '../../shared/ui/field-error';
import { Modal } from '../../shared/ui/modal';
import { FORM_A11Y } from '../../shared/ui/form-a11y';
import { CURRENT_THAI_YEAR, DegreeType, degreePreset, detectDegreeType } from './degree-presets';

@Component({
  selector: 'app-curriculum-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, Modal, FieldError, DocumentViewer],
  templateUrl: './curriculum-form-dialog.html',
})
export class CurriculumFormDialog {
  readonly open = model(false);
  readonly curriculum = input<Curriculum | null>(null);
  readonly saved = output<void>();

  private readonly api = inject(CurriculumApi);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly degreeLevels = DEGREE_LEVELS;
  protected readonly curriculumTypes = CURRICULUM_TYPES;
  protected readonly currentYear = CURRENT_THAI_YEAR;
  protected readonly fileName = storedFileName;

  protected readonly form = this.fb.group({
    curriculumCode: ['', [Validators.required, Validators.maxLength(50)]],
    curriculumNameTh: ['', [Validators.required, Validators.maxLength(255)]],
    curriculumNameEn: [''],
    curriculumYear: [
      CURRENT_THAI_YEAR,
      [Validators.required, Validators.min(2400), Validators.max(2700)],
    ],
    curriculumType: ['NEW' as CurriculumType, Validators.required],
    startAcademicYear: [
      CURRENT_THAI_YEAR,
      [Validators.required, Validators.min(2400), Validators.max(2700)],
    ],
    councilApprovalDate: [''],
    degreeLevel: ['BACHELOR' as DegreeLevel, Validators.required],
    degreeType: ['SCIENCE' as DegreeType],
    degreeNameTh: ['', Validators.required],
    degreeNameEn: [''],
    degreeAbbrTh: ['', Validators.required],
    degreeAbbrEn: [''],
    status: ['ACTIVE'],
    description: [''],
  });

  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly presetNotice = signal('');
  protected readonly tqf2File = signal<File | null>(null);
  protected readonly fileError = signal('');
  protected readonly existingFiles = signal<string[]>([]);
  protected readonly viewerOpen = signal(false);
  protected readonly viewerPath = signal<string | null>(null);
  protected readonly viewerDocs = computed(() =>
    this.existingFiles().map((filePath) => ({ filePath, categoryLabel: 'มคอ.2' })),
  );

  constructor() {
    // Reset the form every time the dialog opens for a (possibly different) curriculum.
    effect(() => {
      if (!this.open()) return;
      const item = this.curriculum();
      untracked(() => this.reset(item));
    });
  }

  protected isCustomDegree(): boolean {
    return this.form.controls.degreeType.value === 'CUSTOM';
  }

  protected applyDegreePreset(): void {
    const { degreeType, degreeLevel } = this.form.getRawValue();
    if (degreeType === 'CUSTOM') return;
    this.form.patchValue(degreePreset(degreeLevel, degreeType));
    // Changing a select rewrites the degree name fields; tell screen-reader users (WCAG 4.1.3).
    this.presetNotice.set('เติมชื่อปริญญาและชื่อย่อตามระดับหลักสูตรแล้ว');
  }

  protected selectFile(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const file = inputEl.files?.[0] ?? null;
    this.fileError.set('');
    if (file && !isPdfFile(file)) {
      this.fileError.set('รองรับเฉพาะไฟล์ PDF');
      inputEl.value = '';
      this.tqf2File.set(null);
      return;
    }
    if (file && file.size > MAX_PDF_SIZE_BYTES) {
      this.fileError.set('ไฟล์ต้องมีขนาดไม่เกิน 50 MB');
      inputEl.value = '';
      this.tqf2File.set(null);
      return;
    }
    this.tqf2File.set(file);
  }

  protected preview(path: string): void {
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }

  protected async removeFile(path: string): Promise<void> {
    const id = this.curriculum()?.curriculumId;
    if (!id) return;
    const ok = await this.confirm.confirm(`ต้องการลบไฟล์ “${storedFileName(path)}” หรือไม่?`);
    if (!ok) return;
    try {
      const updated = await this.api.deleteTqf2File(id, path);
      this.existingFiles.set(splitStoredFilePaths(updated.tqf2FilePaths));
      this.toast.success('ลบไฟล์สำเร็จ');
      this.saved.emit();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบไฟล์ไม่สำเร็จ'));
    }
  }

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const payload: CreateCurriculumRequest = {
      curriculumCode: v.curriculumCode.trim(),
      curriculumNameTh: v.curriculumNameTh.trim(),
      curriculumNameEn: v.curriculumNameEn.trim() || null,
      curriculumYear: Number(v.curriculumYear),
      curriculumType: v.curriculumType,
      startAcademicYear: Number(v.startAcademicYear),
      councilApprovalDate: v.councilApprovalDate || null,
      degreeLevel: v.degreeLevel,
      degreeNameTh: v.degreeNameTh.trim() || null,
      degreeNameEn: v.degreeNameEn.trim() || null,
      degreeAbbrTh: v.degreeAbbrTh.trim() || null,
      degreeAbbrEn: v.degreeAbbrEn.trim() || null,
      status: v.status,
      description: v.description.trim() || null,
    };

    this.saving.set(true);
    try {
      const existing = this.curriculum();
      let id: number;
      if (existing) {
        await this.api.update(existing.curriculumId, payload);
        id = existing.curriculumId;
      } else {
        id = (await this.api.create(payload)).curriculumId;
      }

      const file = this.tqf2File();
      if (file) {
        try {
          await this.api.uploadTqf2File(id, file);
        } catch (error) {
          this.toast.error(getApiErrorMessage(error, 'บันทึกหลักสูตรแล้ว แต่แนบไฟล์ มคอ.2 ไม่สำเร็จ'));
        }
      }
      this.toast.success(existing ? 'แก้ไขหลักสูตรแล้ว' : 'เพิ่มหลักสูตรแล้ว');
      this.saved.emit();
      this.open.set(false);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }

  private reset(item: Curriculum | null): void {
    this.submitted.set(false);
    this.tqf2File.set(null);
    this.fileError.set('');
    this.existingFiles.set(splitStoredFilePaths(item?.tqf2FilePaths));
    if (item) {
      this.form.reset({
        curriculumCode: item.curriculumCode,
        curriculumNameTh: item.curriculumNameTh,
        curriculumNameEn: item.curriculumNameEn ?? '',
        curriculumYear: item.curriculumYear,
        curriculumType: item.curriculumType,
        startAcademicYear: item.startAcademicYear,
        councilApprovalDate: item.councilApprovalDate?.slice(0, 10) ?? '',
        degreeLevel: item.degreeLevel,
        degreeType: detectDegreeType(item.degreeLevel, {
          degreeNameTh: item.degreeNameTh ?? '',
          degreeNameEn: item.degreeNameEn ?? '',
          degreeAbbrTh: item.degreeAbbrTh ?? '',
          degreeAbbrEn: item.degreeAbbrEn ?? '',
        }),
        degreeNameTh: item.degreeNameTh ?? '',
        degreeNameEn: item.degreeNameEn ?? '',
        degreeAbbrTh: item.degreeAbbrTh ?? '',
        degreeAbbrEn: item.degreeAbbrEn ?? '',
        status: item.status,
        description: item.description ?? '',
      });
    } else {
      this.form.reset();
      this.applyDegreePreset();
      this.presetNotice.set('');
    }
  }
}
