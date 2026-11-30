import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient, toFileFormData } from './api-client';

export type CreateLecturerForMajorRequest = M.CreateLecturerRequest & {
  roleType: string;
  startDate: string;
  remark?: string | null;
};

@Injectable({ providedIn: 'root' })
export class LecturerApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.LecturerQueryParams) {
    return this.api.get<M.PagedResult<M.Lecturer>>('Lecturers', params);
  }
  getById(id: number) {
    return this.api.get<M.LecturerDetail>(`Lecturers/${id}`);
  }
  create(payload: M.CreateLecturerRequest) {
    return this.api.post<M.Lecturer>('Lecturers', payload);
  }
  update(id: number, payload: M.CreateLecturerRequest) {
    return this.api.put<M.Lecturer>(`Lecturers/${id}`, payload);
  }
  remove(id: number) {
    return this.api.delete<void>(`Lecturers/${id}`);
  }
  uploadImage(id: number, file: File) {
    return this.api.post<M.Lecturer>(`Lecturers/${id}/image`, toFileFormData([file], 'file'));
  }
  removeImage(id: number) {
    return this.api.delete<M.Lecturer>(`Lecturers/${id}/image`);
  }

  getRoles(params?: M.LecturerMajorRoleQueryParams) {
    return this.api.get<M.PagedResult<M.LecturerMajorRole>>('LecturerMajorRoles', params);
  }
  getByMajor(majorId: number, params?: M.BaseQueryParams) {
    return this.api.get<M.PagedResult<M.LecturerMajorRole>>(`majors/${majorId}/lecturers`, params);
  }
  addExistingToMajor(majorId: number, payload: Omit<M.CreateLecturerMajorRoleRequest, 'majorId'>) {
    return this.api.post<M.LecturerMajorRole>(`majors/${majorId}/lecturers`, payload);
  }
  createForMajor(majorId: number, payload: CreateLecturerForMajorRequest) {
    return this.api.post<M.LecturerDetail>(`majors/${majorId}/lecturers/new`, payload);
  }
  updateRole(id: number, payload: M.UpdateLecturerMajorRoleRequest) {
    return this.api.put<M.LecturerMajorRole>(`LecturerMajorRoles/${id}`, payload);
  }
  reorderRole(id: number, newOrder: number) {
    return this.api.put<void>(`LecturerMajorRoles/${id}/reorder`, { newOrder });
  }
  removeRole(id: number) {
    return this.api.delete<void>(`LecturerMajorRoles/${id}`);
  }

  createQualification(payload: M.CreateLecturerQualificationRequest) {
    return this.api.post<M.LecturerQualification>('LecturerQualifications', payload);
  }
  updateQualification(id: number, payload: M.UpdateLecturerQualificationRequest) {
    return this.api.put<M.LecturerQualification>(`LecturerQualifications/${id}`, payload);
  }
  removeQualification(id: number) {
    return this.api.delete<void>(`LecturerQualifications/${id}`);
  }
}
