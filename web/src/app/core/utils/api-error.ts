import { HttpErrorResponse } from '@angular/common/http';

/**
 * Reads the Thai `message` the backend returns for expected errors.
 * ProblemDetails `title` is skipped: the backend never sets it, so it is always ASP.NET's English
 * default ("Not Found", "Bad Request") and the caller's Thai fallback says more.
 */
export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  // 0 = no response at all; 502/503/504 = a reverse proxy in front of the API could not reach it.
  if ([0, 502, 503, 504].includes(error.status)) {
    return 'ไม่สามารถเชื่อมต่อเซิร์ฟเวอร์ได้ กรุณาตรวจสอบว่า backend ทำงานอยู่';
  }

  const body: unknown = error.error;
  if (body && typeof body === 'object') {
    const message = (body as { message?: unknown }).message;
    if (typeof message === 'string' && message.trim()) return message;
    return fallback;
  }
  if (typeof body === 'string' && body.trim() && !body.trim().startsWith('<')) return body.trim();
  return fallback;
}
