import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';

import { AuthStore } from '../../core/auth/auth.store';
import { Major } from '../../core/models';
import { MajorApi } from '../../core/services/major.service';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { getApiErrorMessage } from '../../core/utils/api-error';
import {
  MAX_PDF_SIZE_BYTES,
  isPdfFile,
  splitStoredFilePaths,
  storedFileName,
} from '../../core/utils/files';
import { DocumentItem, DocumentViewer } from '../../shared/ui/document-viewer';
import { Modal } from '../../shared/ui/modal';

/**
 * A major's documents: view its career-guidance PDFs and the curriculum's มคอ.2,
 * and (staff) add or delete career PDFs at any time, not only while creating the major.
 */
@Component({
  selector: 'app-major-documents-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Modal, DocumentViewer],
  templateUrl: './major-documents-dialog.html',
})
export class MajorDocumentsDialog {
  readonly open = model(false);
  readonly major = input<Major | null>(null);
  /** Emitted after files were added or deleted, so the opener can reload its rows. */
  readonly changed = output<void>();

  private readonly api = inject(MajorApi);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly fileName = storedFileName;

  /** Follows the input, then the server's answer after each upload or delete. */
  protected readonly careerFiles = linkedSignal(() =>
    splitStoredFilePaths(this.major()?.careerFilePaths),
  );
  protected readonly tqf2Files = computed(() => splitStoredFilePaths(this.major()?.tqf2FilePaths));
  protected readonly heading = computed(() => {
    const m = this.major();
    return m ? `เอกสาร: ${m.majorNameTh} (${m.majorCode})` : 'เอกสาร';
  });

  protected readonly selectedFiles = signal<File[]>([]);
  protected readonly fileError = signal('');
  protected readonly uploading = signal(false);

  protected readonly viewerOpen = signal(false);
  protected readonly viewerPath = signal<string | null>(null);
  protected readonly viewerDocs = computed<DocumentItem[]>(() => [
    ...this.careerFiles().map((filePath) => ({ filePath, categoryLabel: 'แนวทางอาชีพ' })),
    ...this.tqf2Files().map((filePath) => ({ filePath, categoryLabel: 'มคอ.2' })),
  ]);

  constructor() {
    // A file picked for one major must not be uploaded to the next one opened.
    effect(() => {
      if (!this.open()) return;
      this.major();
      untracked(() => {
        this.selectedFiles.set([]);
        this.fileError.set('');
      });
    });
  }

  protected preview(path: string): void {
    this.viewerPath.set(path);
    this.viewerOpen.set(true);
  }

  protected selectFiles(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const files = Array.from(inputEl.files ?? []);
    this.fileError.set('');
    if (files.some((file) => !isPdfFile(file))) {
      this.fileError.set('รองรับเฉพาะไฟล์ PDF');
    } else if (files.some((file) => file.size > MAX_PDF_SIZE_BYTES)) {
      this.fileError.set('แต่ละไฟล์ต้องมีขนาดไม่เกิน 50 MB');
    }
    if (this.fileError()) {
      inputEl.value = '';
      this.selectedFiles.set([]);
      return;
    }
    this.selectedFiles.set(files);
  }

  protected async upload(input: HTMLInputElement): Promise<void> {
    const id = this.major()?.majorId;
    const files = this.selectedFiles();
    if (!id || this.uploading()) return;
    if (!files.length) {
      // The button only looks disabled (it stays focusable), so say why nothing happened.
      this.fileError.set('กรุณาเลือกไฟล์ PDF ก่อนกดอัปโหลด');
      input.focus();
      return;
    }
    this.uploading.set(true);
    try {
      const updated = await this.api.uploadCareerFiles(id, files);
      this.careerFiles.set(splitStoredFilePaths(updated.careerFilePaths));
      this.selectedFiles.set([]);
      input.value = '';
      this.toast.success(`เพิ่มเอกสาร ${files.length} ไฟล์แล้ว`);
      this.changed.emit();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'อัปโหลดเอกสารไม่สำเร็จ'));
    } finally {
      this.uploading.set(false);
    }
  }

  protected async remove(path: string): Promise<void> {
    const id = this.major()?.majorId;
    if (!id) return;
    const ok = await this.confirm.confirm({
      title: 'ลบเอกสาร',
      message: `ต้องการลบไฟล์ “${storedFileName(path)}” หรือไม่?`,
      confirmText: 'ลบ',
    });
    if (!ok) return;
    try {
      const updated = await this.api.deleteCareerFile(id, path);
      this.careerFiles.set(splitStoredFilePaths(updated.careerFilePaths));
      this.toast.success('ลบไฟล์แล้ว');
      this.changed.emit();
    } catch (error) {
      this.toast.error(getApiErrorMessage(error, 'ลบไฟล์ไม่สำเร็จ'));
    }
  }
}
