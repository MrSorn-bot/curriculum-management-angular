import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { MajorMaster } from '../../core/models';
import { NavigationHistory } from '../../core/navigation/navigation-history';
import { CurriculumApi } from '../../core/services/curriculum.service';
import { MajorApi } from '../../core/services/major.service';
import { MajorMasterApi } from '../../core/services/master-data.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import { isPdfFile, splitStoredFilePaths, storedFileName } from '../../core/utils/files';
import { toNumberOrNull } from '../../core/utils/signals';
import { BackButton } from '../../shared/ui/back-button';
import { DocumentViewer } from '../../shared/ui/document-viewer';
import { FieldError } from '../../shared/ui/field-error';
import { FORM_A11Y } from '../../shared/ui/form-a11y';

@Component({
  selector: 'app-major-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, FORM_A11Y, BackButton, FieldError, DocumentViewer],
  templateUrl: './major-form.html',
})
export class MajorForm implements OnInit {
  /** Route param on edit. */
  readonly majorId = input<string>();
  /** Route param or `?curriculumId=` on create. */
  readonly curriculumId = input<string>();

  private readonly router = inject(Router);
  private readonly history = inject(NavigationHistory);
  private readonly majorApi = inject(MajorApi);
  private readonly curriculumApi = inject(CurriculumApi);
  private readonly masterApi = inject(MajorMasterApi);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);

  protected readonly fileName = storedFileName;
  protected readonly editId = computed(() => toNumberOrNull(this.majorId()));

  protected readonly form = inject(NonNullableFormBuilder).group({
    curriculumId: [0],
    majorMasterId: [0, Validators.min(1)],
    majorCode: ['', [Validators.required, Validators.maxLength(30)]],
    majorNameTh: [''],
    majorNameEn: [''],
    minTotalCredits: [0, [Validators.required, Validators.min(0)]],
    status: ['ACTIVE'],
    description: [''],
  });

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly submitted = signal(false);
  protected readonly curriculumName = signal('');
  /** Known from the route when adding, and from the loaded major when editing. */
  private readonly parentCurriculumId = signal<number | null>(null);
  /** The curriculum's majors: where "ย้อนกลับ" goes when the form was opened directly. */
  protected readonly backLink = computed(() => {
    const curriculumId = this.parentCurriculumId() ?? toNumberOrNull(this.curriculumId());
    return curriculumId ? ['/curriculums', curriculumId, 'majors'] : ['/curriculums'];
  });
  protected readonly masters = signal<MajorMaster[]>([]);
  protected readonly newFiles = signal<File[]>([]);
  protected readonly existingFiles = signal<string[]>([]);
  protected readonly viewerOpen = signal(false);
  protected readonly viewerPath = signal<string | null>(null);
  protected readonly viewerDocs = computed(() =>
    this.existingFiles().map((filePath) => ({ filePath, categoryLabel: 'แนวทางอาชีพ' })),
  );

  private readonly masterId = toSignal(this.form.controls.majorMasterId.valueChanges, {
    initialValue: 0,
  });
  protected readonly selectedMaster = computed(
    () => this.masters().find((m) => m.majorMasterId === Number(this.masterId())) ?? null,
  );

  async ngOnInit(): Promise<void> {
    try {
      const masters = await this.masterApi.getAll({
        pageIndex: 1,
        pageSize: 200,
        status: 'ACTIVE',
      });
      this.masters.set(masters.data);

      const id = this.editId();
      if (id) {
        const major = await this.majorApi.getById(id);
        this.form.reset({
          curriculumId: major.curriculumId,
          majorMasterId: major.majorMasterId,
          majorCode: major.majorCode,
          majorNameTh: major.majorNameTh,
          majorNameEn: major.majorNameEn ?? '',
          minTotalCredits: major.minTotalCredits,
          status: major.status,
          description: major.description ?? '',
        });
        this.existingFiles.set(splitStoredFilePaths(major.careerFilePaths));
      } else {
        const curriculumId = toNumberOrNull(this.curriculumId());
        if (!curriculumId) {
          this.toast.error('ไม่พบหลักสูตร กรุณาเลือกหลักสูตรก่อนเพิ่มสาขาวิชา');
          await this.router.navigate(['/curriculums']);
          return;
        }
        this.form.controls.curriculumId.setValue(curriculumId);
      }
      const curriculum = await this.curriculumApi.getById(this.form.controls.curriculumId.value);
      this.curriculumName.set(curriculum.curriculumNameTh);
      this.parentCurriculumId.set(curriculum.curriculumId);
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ไม่สามารถโหลดข้อมูลสาขาวิชาได้'));
    } finally {
      this.loading.set(false);
    }
  }

  protected selectFiles(event: Event): void {
    const files = Array.from((event.target as HTMLInputElement).files ?? []);
    const pdfs = files.filter(isPdfFile);
    if (pdfs.length !== files.length) this.toast.info('เลือกได้เฉพาะไฟล์ PDF ไฟล์อื่นถูกข้ามไป');
    this.newFiles.set(pdfs);
  }

  protected preview(path: string): void {
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }

  protected async removeFile(path: string): Promise<void> {
    const id = this.editId();
    if (!id) return;
    if (!(await this.confirm.confirm(`ต้องการลบไฟล์ “${storedFileName(path)}” หรือไม่?`))) return;
    try {
      const major = await this.majorApi.deleteCareerFile(id, path);
      this.existingFiles.set(splitStoredFilePaths(major.careerFilePaths));
      this.toast.success('ลบไฟล์สำเร็จ');
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบไฟล์ไม่สำเร็จ'));
    }
  }

  /** Cancel and after-save: back to the page the form was opened from. */
  protected async back(): Promise<void> {
    await this.history.back(this.router.createUrlTree(this.backLink()));
  }

  protected async save(): Promise<void> {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const master = this.selectedMaster();
    const payload = {
      curriculumId: v.curriculumId,
      majorMasterId: Number(v.majorMasterId),
      majorCode: v.majorCode.trim(),
      majorNameTh: (master?.nameTh ?? v.majorNameTh).trim(),
      majorNameEn: (master?.nameEn ?? v.majorNameEn).trim() || null,
      description: v.description.trim() || null,
      minTotalCredits: Number(v.minTotalCredits),
      status: v.status,
    };

    this.saving.set(true);
    try {
      const id = this.editId();
      const savedId = id ?? (await this.majorApi.create(payload)).majorId;
      if (id) await this.majorApi.update(id, payload);
      if (this.newFiles().length) await this.majorApi.uploadCareerFiles(savedId, this.newFiles());
      this.toast.success('บันทึกข้อมูลสาขาวิชาและเอกสารสำเร็จ');
      await this.back();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'บันทึกข้อมูลสาขาวิชาไม่สำเร็จ'));
    } finally {
      this.saving.set(false);
    }
  }
}
