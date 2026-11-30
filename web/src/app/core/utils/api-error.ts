import { HttpErrorResponse } from '@angular/common/http';

/** Reads the Thai `message` (or ProblemDetails `title`) the backend returns for expected errors. */
export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) return 'ไม่สามารถเชื่อมต่อเซิร์ฟเวอร์ได้ กรุณาตรวจสอบว่า backend ทำงานอยู่';

  const body: unknown = error.error;
  if (body && typeof body === 'object') {
    const data = body as { message?: unknown; title?: unknown };
    const message = data.message ?? data.title;
    if (typeof message === 'string' && message.trim()) return message;
  }
  if (typeof body === 'string' && body.trim() && !body.trim().startsWith('<')) return body.trim();
  return fallback;
}
