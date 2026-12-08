import { PagedResult } from '../models';

import { BASE_PATH } from './base-path';

const ABSOLUTE_URL = /^https?:\/\//i;

/**
 * Backend returns paths like `/uploads/...`; they are served through the same origin under the
 * app's base path, so the base path is put in front.
 */
export function resolveBackendUrl(path?: string | null): string {
  if (!path) return '';
  if (ABSOLUTE_URL.test(path)) return path;
  return `${BASE_PATH}/${path.replace(/^\/+/, '')}`;
}

/** Multiple stored files are joined with `|` in a single column. */
export function splitStoredFilePaths(value?: string | null): string[] {
  return (value ?? '')
    .split('|')
    .map((path) => path.trim())
    .filter(Boolean);
}

/** Uploaded files are stored as `<32 hex>_<original name>`; show only the original name. */
export function storedFileName(path: string): string {
  const fileName = path.split('/').filter(Boolean).at(-1) ?? path;
  return fileName.replace(/^[0-9a-f]{32}_/i, '');
}

export async function fetchAllPages<T>(
  loadPage: (pageIndex: number) => Promise<PagedResult<T>>,
): Promise<T[]> {
  const result: T[] = [];
  let pageIndex = 1;
  let totalPages = 1;
  do {
    const page = await loadPage(pageIndex);
    result.push(...page.data);
    totalPages = page.totalPages;
    pageIndex += 1;
  } while (pageIndex <= totalPages);
  return result;
}

export const MAX_PDF_SIZE_BYTES = 50 * 1024 * 1024;

export function isPdfFile(file: File): boolean {
  return file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf');
}
