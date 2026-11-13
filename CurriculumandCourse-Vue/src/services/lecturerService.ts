import api from './api'
import type { PagedResult } from '@/models/common'
import type { Lecturer, LecturerDetail, LecturerQueryParams, CreateLecturerRequest } from '@/models/lecturer'
import type { LecturerMajorRole, LecturerMajorRoleQueryParams, CreateLecturerMajorRoleRequest, UpdateLecturerMajorRoleRequest } from '@/models/lecturer-major-role'
import type { LecturerQualification, CreateLecturerQualificationRequest, UpdateLecturerQualificationRequest } from '@/models/lecturer-qualification'

export const lecturerService = {
  getAll(params?: LecturerQueryParams) {
    return api.get<PagedResult<Lecturer>>('/Lecturers', { params })
  },
  getById(id: number) {
    return api.get<LecturerDetail>(`/Lecturers/${id}`)
  },
  create(payload: CreateLecturerRequest) {
    return api.post<Lecturer>('/Lecturers', payload)
  },
  update(id: number, payload: CreateLecturerRequest) {
    return api.put<Lecturer>(`/Lecturers/${id}`, payload)
  },
  remove(id: number) {
    return api.delete<void>(`/Lecturers/${id}`)
  },
  uploadImage(id: number, file: File) {
    const formData = new FormData()
    formData.append('file', file)
    return api.post<Lecturer>(`/Lecturers/${id}/image`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },
  removeImage(id: number) {
    return api.delete<Lecturer>(`/Lecturers/${id}/image`)
  },
  getRoles(params?: LecturerMajorRoleQueryParams) {
    return api.get<PagedResult<LecturerMajorRole>>('/LecturerMajorRoles', { params })
  },
  getByMajor(majorId: number, params?: { search?: string | null; pageIndex?: number; pageSize?: number }) {
    return api.get<PagedResult<LecturerMajorRole>>(`/majors/${majorId}/lecturers`, { params })
  },
  addExistingToMajor(majorId: number, payload: Omit<CreateLecturerMajorRoleRequest, 'majorId'>) {
    return api.post<LecturerMajorRole>(`/majors/${majorId}/lecturers`, payload)
  },
  createForMajor(majorId: number, payload: CreateLecturerRequest & { roleType: string; startDate: string; remark?: string | null }) {
    return api.post<LecturerDetail>(`/majors/${majorId}/lecturers/new`, payload)
  },
  updateRole(id: number, payload: UpdateLecturerMajorRoleRequest) {
    return api.put<LecturerMajorRole>(`/LecturerMajorRoles/${id}`, payload)
  },
  reorderRole(id: number, newOrder: number) {
    return api.put<void>(`/LecturerMajorRoles/${id}/reorder`, { newOrder })
  },
  removeRole(id: number) { return api.delete<void>(`/LecturerMajorRoles/${id}`) },
  createQualification(payload: CreateLecturerQualificationRequest) {
    return api.post<LecturerQualification>('/LecturerQualifications', payload)
  },
  updateQualification(id: number, payload: UpdateLecturerQualificationRequest) {
    return api.put<LecturerQualification>(`/LecturerQualifications/${id}`, payload)
  },
  removeQualification(id: number) { return api.delete<void>(`/LecturerQualifications/${id}`) },
}
