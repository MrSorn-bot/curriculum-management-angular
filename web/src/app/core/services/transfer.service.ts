import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient, toFileFormData } from './api-client';

@Injectable({ providedIn: 'root' })
export class CurriculumTransferApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.CurriculumTransferQueryParams) {
    return this.api.get<M.PagedResult<M.CurriculumTransfer>>('CurriculumTransfers', params);
  }
  getById(id: number) {
    return this.api.get<M.CurriculumTransfer>(`CurriculumTransfers/${id}`);
  }
  create(payload: M.CreateCurriculumTransferRequest) {
    return this.api.post<M.CurriculumTransfer>('CurriculumTransfers', payload);
  }
  update(id: number, payload: M.UpdateCurriculumTransferRequest) {
    return this.api.put<M.CurriculumTransfer>(`CurriculumTransfers/${id}`, payload);
  }
  uploadFiles(id: number, files: File[]) {
    return this.api.post<M.CurriculumTransfer>(
      `CurriculumTransfers/${id}/files`,
      toFileFormData(files),
    );
  }
  deleteFile(id: number, filePath: string) {
    return this.api.delete<M.CurriculumTransfer>(`CurriculumTransfers/${id}/files`, { filePath });
  }
  remove(id: number) {
    return this.api.delete<void>(`CurriculumTransfers/${id}`);
  }
  getCoursePairs(id: number) {
    return this.api.get<M.CurriculumTransferCoursePair[]>(`CurriculumTransfers/${id}/courses`);
  }
  getCourseOptions(id: number) {
    return this.api.get<M.CurriculumTransferCourseOptions>(
      `CurriculumTransfers/${id}/course-options`,
    );
  }
  addCoursePair(id: number, payload: M.CreateCurriculumTransferCoursePairRequest) {
    return this.api.post<M.CurriculumTransferCoursePair[]>(
      `CurriculumTransfers/${id}/courses`,
      payload,
    );
  }
  addCoursePairs(id: number, payload: M.CreateCurriculumTransferCoursePairRequest[]) {
    return this.api.post<M.CurriculumTransferCoursePair[]>(
      `CurriculumTransfers/${id}/courses/bulk`,
      payload,
    );
  }
  removeCoursePair(id: number, pairId: number) {
    return this.api.delete<void>(`CurriculumTransfers/${id}/courses/${pairId}`);
  }
}

@Injectable({ providedIn: 'root' })
export class ShortCourseTransferApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.ShortCourseTransferQueryParams) {
    return this.api.get<M.PagedResult<M.ShortCourseTransfer>>('ShortCourseTransfers', params);
  }
  getSources(params?: M.ShortCourseTransferSourceQueryParams) {
    return this.api.get<M.PagedResult<M.ShortCourseTransferSourceSummary>>(
      'ShortCourseTransfers/sources',
      params,
    );
  }
  getById(id: number) {
    return this.api.get<M.ShortCourseTransfer>(`ShortCourseTransfers/${id}`);
  }
  create(payload: M.CreateShortCourseTransferRequest) {
    return this.api.post<M.ShortCourseTransfer>('ShortCourseTransfers', payload);
  }
  update(id: number, payload: M.UpdateShortCourseTransferRequest) {
    return this.api.put<M.ShortCourseTransfer>(`ShortCourseTransfers/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`ShortCourseTransfers/${id}`);
  }
  getTargetCourseOptions(params: M.TargetCourseOptionQueryParams) {
    return this.api.get<M.TargetCourseOption[]>(
      'ShortCourseTransfers/target-course-options',
      params,
    );
  }
  createBulk(payload: M.BulkCreateShortCourseTransferRequest) {
    return this.api.post<M.BulkCreateShortCourseTransferResult>(
      'ShortCourseTransfers/bulk',
      payload,
    );
  }
}
