import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { BASE_PATH } from '../utils/base-path';

/**
 * All backend calls go through the same-origin `api` path under the app's base path
 * (`/api` in dev, proxied to the backend; `<base path>/api` when deployed under a sub-path).
 */
export const API_BASE_URL = `${BASE_PATH}/api`;

export type QueryParams = object;

type QueryValue = string | number | boolean;

/** Drops empty values so the backend sees "no filter" rather than an empty string filter. */
export function toHttpParams(params?: QueryParams | null): HttpParams {
  let httpParams = new HttpParams();
  if (!params) return httpParams;

  for (const [key, value] of Object.entries(params) as [string, unknown][]) {
    if (value === '' || value === null || value === undefined) continue;
    if (Array.isArray(value)) {
      for (const item of value as QueryValue[]) httpParams = httpParams.append(key, String(item));
    } else {
      httpParams = httpParams.set(key, String(value as QueryValue));
    }
  }
  return httpParams;
}

export function toFileFormData(files: File[], fieldName = 'files'): FormData {
  const formData = new FormData();
  for (const file of files) formData.append(fieldName, file);
  return formData;
}

/** Thin promise-based wrapper so feature code can use async/await like the original app. */
@Injectable({ providedIn: 'root' })
export class ApiClient {
  private readonly http = inject(HttpClient);

  get<T>(path: string, params?: QueryParams | null): Promise<T> {
    return firstValueFrom(this.http.get<T>(this.url(path), { params: toHttpParams(params) }));
  }

  getBlob(path: string, params?: QueryParams | null): Promise<Blob> {
    return firstValueFrom(
      this.http.get(this.url(path), { params: toHttpParams(params), responseType: 'blob' }),
    );
  }

  post<T>(path: string, body: unknown, params?: QueryParams | null): Promise<T> {
    return firstValueFrom(
      this.http.post<T>(this.url(path), body, { params: toHttpParams(params) }),
    );
  }

  put<T>(path: string, body: unknown): Promise<T> {
    return firstValueFrom(this.http.put<T>(this.url(path), body));
  }

  delete<T>(path: string, params?: QueryParams | null): Promise<T> {
    return firstValueFrom(this.http.delete<T>(this.url(path), { params: toHttpParams(params) }));
  }

  private url(path: string): string {
    return `${API_BASE_URL}/${path.replace(/^\/+/, '')}`;
  }
}
