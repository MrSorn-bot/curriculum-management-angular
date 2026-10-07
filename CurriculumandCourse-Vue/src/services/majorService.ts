import api from './api'
import type {
  Major,
  CreateMajorRequest,
  UpdateMajorRequest,
  MajorQueryParams,
} from '@/models/major'
import type { PagedResult } from '@/models/common'

const toFileFormData = (files: File[]) => {
  const formData = new FormData()
  files.forEach((file) => formData.append('files', file))
  return formData
}

export const majorService = {
  getAll(params?: MajorQueryParams) {
    return api.get<PagedResult<Major>>('/Majors', { params })
  },

  getById(id: number) {
    return api.get<Major>(`/Majors/${id}`)
  },

  create(payload: CreateMajorRequest) {
    return api.post<Major>('/Majors', payload)
  },

  update(id: number, payload: UpdateMajorRequest) {
    return api.put<Major>(`/Majors/${id}`, payload)
  },

  uploadCareerFiles(id: number, files: File[]) {
    return api.post<Major>(`/Majors/${id}/career-files`, toFileFormData(files), {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },

  uploadTqf2Files(id: number, files: File[]) {
    return api.post<Major>(`/Majors/${id}/tqf2-files`, toFileFormData(files), {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },

  deleteCareerFile(id: number, filePath: string) {
    return api.delete<Major>(`/Majors/${id}/career-files`, { params: { filePath } })
  },

  deleteTqf2File(id: number, filePath: string) {
    return api.delete<Major>(`/Majors/${id}/tqf2-files`, { params: { filePath } })
  },

  reorder(id: number, newOrder: number) {
    return api.put<void>(`/Majors/${id}/reorder`, { newOrder })
  },

  remove(id: number) {
    return api.delete<void>(`/Majors/${id}`)
  },
}
