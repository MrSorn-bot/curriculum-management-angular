import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';

import { ReportQueryParams } from '../../core/models';
import { PdfAction, ReportPdfService } from '../../core/ui/report-pdf.service';
import { Icon } from './icon';

/** Preview / print / download buttons for a server-generated report PDF. */
@Component({
  selector: 'app-pdf-actions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  providers: [ReportPdfService],
  template: `
    <div class="flex flex-wrap items-center gap-2">
      <button
        type="button"
        class="btn btn-secondary"
        [attr.aria-disabled]="pdf.loading()"
        (click)="run('preview')"
      >
        <app-icon name="eye" [size]="16" /> ตัวอย่าง PDF
      </button>
      <button
        type="button"
        class="btn btn-secondary"
        [attr.aria-disabled]="pdf.loading()"
        (click)="run('print')"
      >
        <app-icon name="printer" [size]="16" /> พิมพ์
      </button>
      <button
        type="button"
        class="btn btn-secondary"
        [attr.aria-disabled]="pdf.loading()"
        (click)="run('download')"
      >
        <app-icon name="download" [size]="16" />
        {{ pdf.loading() ? 'กำลังสร้าง PDF...' : 'ดาวน์โหลด PDF' }}
      </button>
    </div>
    <span class="sr-only" role="status">{{ pdf.loading() ? 'กำลังสร้าง PDF' : '' }}</span>
    @if (pdf.error()) {
      <p class="mt-2 rounded-md bg-red-50 px-2 py-1 text-sm text-red-700" role="alert">
        {{ pdf.error() }}
      </p>
    }
  `,
})
export class PdfActions {
  readonly reportPath = input.required<string>();
  readonly params = input<ReportQueryParams>({});

  protected readonly pdf = inject(ReportPdfService);

  /* aria-disabled keeps focus on the pressed button while the PDF is generated. */
  protected run(action: PdfAction): void {
    if (this.pdf.loading()) return;
    void this.pdf.open(this.reportPath(), this.params(), action);
  }
}
