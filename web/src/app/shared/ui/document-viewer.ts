import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  model,
} from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';

import { resolveBackendUrl, storedFileName } from '../../core/utils/files';
import { Icon } from './icon';
import { Modal } from './modal';

export interface DocumentItem {
  filePath: string;
  fileName?: string;
  categoryLabel?: string;
}

/** Shows backend-hosted PDFs (มคอ.2, career files, comparison docs) in an iframe. */
@Component({
  selector: 'app-document-viewer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Modal, Icon],
  template: `
    <app-modal [(open)]="open" [heading]="heading()" [description]="currentName()" size="full">
      @if (documents().length > 1) {
        <div class="mb-3 flex flex-wrap gap-2" role="group" aria-label="เลือกเอกสาร">
          @for (doc of documents(); track doc.filePath; let i = $index) {
            <button
              type="button"
              class="btn btn-sm"
              [class.btn-primary]="selectedIndex() === i"
              [class.btn-secondary]="selectedIndex() !== i"
              [attr.aria-pressed]="selectedIndex() === i"
              (click)="selectedIndex.set(i)"
            >
              @if (doc.categoryLabel) {
                <span class="opacity-80">{{ doc.categoryLabel }}:</span>
              }
              {{ nameOf(doc) }}
            </button>
          }
        </div>
      }
      @if (safeUrl(); as src) {
        <iframe
          [src]="src"
          title="ตัวอย่างเอกสาร PDF"
          class="h-[70dvh] w-full rounded-lg border border-slate-200"
        ></iframe>
      } @else {
        <p class="py-12 text-center text-slate-500">ไม่มีเอกสาร</p>
      }
      <ng-container modal-footer>
        @if (currentUrl()) {
          <a
            class="btn btn-secondary"
            [href]="currentUrl()"
            target="_blank"
            rel="noopener noreferrer"
          >
            <app-icon name="external" [size]="16" /> เปิดในแท็บใหม่
          </a>
          <a class="btn btn-secondary" [href]="currentUrl()" [attr.download]="currentName()">
            <app-icon name="download" [size]="16" /> ดาวน์โหลด
          </a>
        }
        <button type="button" class="btn btn-primary" (click)="open.set(false)">ปิด</button>
      </ng-container>
    </app-modal>
  `,
})
export class DocumentViewer {
  readonly open = model(false);
  readonly heading = input('ดูเอกสารแนบ');
  readonly documents = input<DocumentItem[]>([]);
  readonly initialFilePath = input<string | null>(null);

  private readonly sanitizer = inject(DomSanitizer);

  protected readonly selectedIndex = linkedSignal(() => {
    const index = this.documents().findIndex((d) => d.filePath === this.initialFilePath());
    return index >= 0 ? index : 0;
  });

  private readonly current = computed(() => this.documents()[this.selectedIndex()] ?? null);
  protected readonly currentUrl = computed(() => resolveBackendUrl(this.current()?.filePath));
  protected readonly currentName = computed(() => {
    const doc = this.current();
    return doc ? this.nameOf(doc) : '';
  });

  /*
   * Iframes need a trusted resource URL. Safe here: resolveBackendUrl only yields same-origin
   * `/uploads/...` paths or absolute http(s) URLs that the backend itself stored, never user text.
   * Use of bypassSecurityTrust* here was approved by the project owner (security.md rule).
   */
  protected readonly safeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.currentUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  protected nameOf(doc: DocumentItem): string {
    return doc.fileName || storedFileName(doc.filePath);
  }
}
