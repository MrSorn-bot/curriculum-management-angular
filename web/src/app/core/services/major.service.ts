import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient, toFileFormData } from './api-client';

@Injectable({ providedIn: 'root' })
export class MajorApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.MajorQueryParams) {
    return this.api.get<M.PagedResult<M.Major>>('Majors', params);
  }
  getById(id: number) {
    return this.api.get<M.Major>(`Majors/${id}`);
  }
  create(payload: M.CreateMajorRequest) {
    return this.api.post<M.Major>('Majors', payload);
  }
  update(id: number, payload: M.UpdateMajorRequest) {
    return this.api.put<M.Major>(`Majors/${id}`, payload);
  }
  uploadCareerFiles(id: number, files: File[]) {
    return this.api.post<M.Major>(`Majors/${id}/career-files`, toFileFormData(files));
  }
  deleteCareerFile(id: number, filePath: string) {
    return this.api.delete<M.Major>(`Majors/${id}/career-files`, { filePath });
  }
  reorder(id: number, newOrder: number) {
    return this.api.put<void>(`Majors/${id}/reorder`, { newOrder });
  }
  remove(id: number) {
    return this.api.delete<void>(`Majors/${id}`);
  }
}
