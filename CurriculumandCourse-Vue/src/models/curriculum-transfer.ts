import type { BaseQueryParams, EntityStatus } from './common'

export interface CurriculumTransfer {
  curriculumTransferId: number
  oldCurriculumId: number
  oldCurriculumCode: string
  oldCurriculumNameTh: string
  oldCurriculumYear: number
  newCurriculumId: number
  newCurriculumCode: string
  newCurriculumNameTh: string
  newCurriculumYear: number
  comparisonFilePaths: string | null
  status: EntityStatus | string
}

export interface CreateCurriculumTransferRequest {
  oldCurriculumId: number
  newCurriculumId: number
  status: EntityStatus | string
}

export type UpdateCurriculumTransferRequest = CreateCurriculumTransferRequest

export interface CurriculumTransferQueryParams extends BaseQueryParams {
  oldCurriculumId?: number | null
  newCurriculumId?: number | null
  status?: EntityStatus | string | null
}
