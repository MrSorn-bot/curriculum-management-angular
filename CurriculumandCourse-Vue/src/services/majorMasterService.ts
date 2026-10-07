import api from './api'
import type { MajorMaster, MajorMasterQueryParams, SaveMajorMasterRequest } from '@/models/major-master'
import type { PagedResult } from '@/models/common'
export const majorMasterService = { getAll: (params?: MajorMasterQueryParams) => api.get<PagedResult<MajorMaster>>('/MajorMasters', { params }), getById: (id: number) => api.get<MajorMaster>(`/MajorMasters/${id}`), create: (payload: SaveMajorMasterRequest) => api.post<MajorMaster>('/MajorMasters', payload), update: (id: number, payload: SaveMajorMasterRequest) => api.put<MajorMaster>(`/MajorMasters/${id}`, payload), remove: (id: number) => api.delete<void>(`/MajorMasters/${id}`) }
