import type { BaseQueryParams, EntityStatus } from './common'

export interface Major {
  majorId: number
  curriculumId: number
  majorMasterId: number
  majorCode: string
  curriculumCode: string
  curriculumNameTh: string
  curriculumYear?: number | null
  majorNameTh: string
  majorNameEn: string | null
  description: string | null
  careerFilePaths: string | null
  tqf2FilePaths: string | null
  minTotalCredits: number
  status: EntityStatus | string
  sortOrder: number
}

export interface CreateMajorRequest {
  curriculumId: number
  majorMasterId: number
  majorCode: string
  majorNameTh: string
  majorNameEn?: string | null
  description?: string | null
  minTotalCredits: number
  status: EntityStatus | string
}

export type UpdateMajorRequest = CreateMajorRequest

export interface MajorQueryParams extends BaseQueryParams {
  curriculumId?: number | null
  majorMasterId?: number | null
  status?: EntityStatus | string | null
}
