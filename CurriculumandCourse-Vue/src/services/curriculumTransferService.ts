import api from './api'
import type { PagedResult } from '@/models/common'
import type {
  CurriculumTransfer,
  CreateCurriculumTransferRequest,
  UpdateCurriculumTransferRequest,
  CurriculumTransferQueryParams,
  CurriculumTransferCoursePair,
  CreateCurriculumTransferCoursePairRequest,
  CurriculumTransferCourseOptions,
} from '@/models/curriculum-transfer'

const toFileFormData = (files: File[]) => {
  const formData = new FormData()
  files.forEach((file) => formData.append('files', file))
  return formData
}

export const curriculumTransferService = {
  getAll: (params?: CurriculumTransferQueryParams) =>
    api.get<PagedResult<CurriculumTransfer>>('/CurriculumTransfers', { params }),

  getById: (id: number) => api.get<CurriculumTransfer>(`/CurriculumTransfers/${id}`),

  create: (payload: CreateCurriculumTransferRequest) =>
    api.post<CurriculumTransfer>('/CurriculumTransfers', payload),

  update: (id: number, payload: UpdateCurriculumTransferRequest) =>
    api.put<CurriculumTransfer>(`/CurriculumTransfers/${id}`, payload),

  uploadFiles: (id: number, files: File[]) =>
    api.post<CurriculumTransfer>(
      `/CurriculumTransfers/${id}/files`,
      toFileFormData(files),
      { headers: { 'Content-Type': 'multipart/form-data' } },
    ),

  deleteFile: (id: number, filePath: string) =>
    api.delete<CurriculumTransfer>(`/CurriculumTransfers/${id}/files`, {
      params: { filePath },
    }),

  remove: (id: number) => api.delete<void>(`/CurriculumTransfers/${id}`),

  getCoursePairs: (id: number) =>
    api.get<CurriculumTransferCoursePair[]>(`/CurriculumTransfers/${id}/courses`),

  getCourseOptions: (id: number) =>
    api.get<CurriculumTransferCourseOptions>(`/CurriculumTransfers/${id}/course-options`),

  addCoursePair: (id: number, payload: CreateCurriculumTransferCoursePairRequest) =>
    api.post<CurriculumTransferCoursePair[]>(`/CurriculumTransfers/${id}/courses`, payload),

  addCoursePairs: (id: number, payload: CreateCurriculumTransferCoursePairRequest[]) =>
    api.post<CurriculumTransferCoursePair[]>(`/CurriculumTransfers/${id}/courses/bulk`, payload),

  removeCoursePair: (id: number, pairId: number) =>
    api.delete<void>(`/CurriculumTransfers/${id}/courses/${pairId}`),
}
