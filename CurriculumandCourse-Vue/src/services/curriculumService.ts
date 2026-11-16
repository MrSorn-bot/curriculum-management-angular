import api from './api'
import type {
  Curriculum,
  CreateCurriculumRequest,
  UpdateCurriculumRequest,
  CurriculumQueryParams,
} from '@/models/curriculum'
import type { PagedResult } from '@/models/common'

export const curriculumService = {
  getAll(params?: CurriculumQueryParams) {
    return api.get<PagedResult<Curriculum>>('/Curriculums', {
      params,
    })
  },

  getById(id: number) {
    return api.get<Curriculum>(`/Curriculums/${id}`)
  },

  create(payload: CreateCurriculumRequest) {
    return api.post<Curriculum>('/Curriculums', payload)
  },

  update(id: number, payload: UpdateCurriculumRequest) {
    return api.put<void>(`/Curriculums/${id}`, payload)
  },

  remove(id: number) {
    return api.delete<void>(`/Curriculums/${id}`)
  },

  /** Replaces the curriculum's single มคอ.2 file. */
  uploadTqf2File(id: number, file: File) {
    const formData = new FormData()
    formData.append('files', file)
    return api.post<Curriculum>(`/Curriculums/${id}/tqf2-files`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },

  deleteTqf2File(id: number, filePath: string) {
    return api.delete<Curriculum>(`/Curriculums/${id}/tqf2-files`, { params: { filePath } })
  },
}