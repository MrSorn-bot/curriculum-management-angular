import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

import { ReportQueryParams } from '../models';
import { ReportApi } from '../services/report.service';

export type PdfAction = 'preview' | 'download' | 'print';

const FALLBACK = 'ไม่สามารถสร้าง PDF จากระบบได้';

async function readPdfError(error: unknown): Promise<string> {
  if (!(error instanceof HttpErrorResponse)) return FALLBACK;
  const body: unknown = error.error;
  if (body instanceof Blob) {
    const text = (await body.text()).trim();
    if (text) {
      try {
        const payload = JSON.parse(text) as {
          message?: unknown;
          detail?: unknown;
          title?: unknown;
        };
        const message = payload.message ?? payload.detail ?? payload.title;
        if (typeof message === 'string' && message.trim()) return message;
      } catch {
        if (!text.startsWith('<')) return text;
      }
    }
  }
  if (error.status === 0) return 'ไม่สามารถเชื่อมต่อเซิร์ฟเวอร์ได้';
  if (error.status === 401) return 'กรุณาเข้าสู่ระบบใหม่อีกครั้ง';
  if (error.status === 403) return 'ไม่มีสิทธิ์เข้าถึงรายงานนี้';
  if (error.status === 404) return 'ไม่พบข้อมูลสำหรับสร้าง PDF';
  if (error.status >= 500) return 'เกิดข้อผิดพลาดจากเซิร์ฟเวอร์ขณะสร้าง PDF';
  return FALLBACK;
}

/** Server-rendered report PDFs: preview / print in a new tab or download. One instance per page. */
@Injectable()
export class ReportPdfService {
  private readonly reportApi = inject(ReportApi);
  private readonly loadingState = signal(false);
  private readonly errorState = signal('');

  readonly loading = this.loadingState.asReadonly();
  readonly error = this.errorState.asReadonly();

  async open(path: string, params: ReportQueryParams, action: PdfAction = 'download') {
    this.loadingState.set(true);
    this.errorState.set('');

    // The window must be opened synchronously inside the click, or popup blockers stop it.
    const popup = action === 'download' ? null : window.open('', '_blank');
    if (popup) popup.opener = null;

    try {
      if (action !== 'download' && !popup) {
        this.errorState.set('เบราว์เซอร์บล็อกหน้าต่าง PDF กรุณาอนุญาต Pop-up สำหรับเว็บไซต์นี้');
        return;
      }
      const blob = await this.reportApi.getPdf(path, params);
      const url = URL.createObjectURL(blob);

      if (action === 'download') {
        const link = document.createElement('a');
        link.href = url;
        link.download = `${path}-report.pdf`;
        document.body.appendChild(link);
        link.click();
        link.remove();
      } else if (popup) {
        if (action === 'print') {
          popup.addEventListener('load', () => setTimeout(() => popup.print(), 100), {
            once: true,
          });
        }
        popup.location.href = url;
      }
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (error) {
      popup?.close();
      console.error('Report PDF failed', path, error);
      this.errorState.set(await readPdfError(error));
    } finally {
      this.loadingState.set(false);
    }
  }
}
