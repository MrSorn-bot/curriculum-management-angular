import type { BaseQueryParams, EntityStatus } from './common.model';

export interface Major {
  majorId: number;
  curriculumId: number;
  majorMasterId: number;
  majorCode: string;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear?: number | null;
  majorNameTh: string;
  majorNameEn: string | null;
  description: string | null;
  careerFilePaths: string | null;
  /** Read-only: มคอ.2 files of the curriculum this major belongs to. */
  tqf2FilePaths: string | null;
  minTotalCredits: number;
  status: EntityStatus | string;
  sortOrder: number;
}

export interface CreateMajorRequest {
  curriculumId: number;
  majorMasterId: number;
  majorCode: string;
  majorNameTh: string;
  majorNameEn?: string | null;
  description?: string | null;
  minTotalCredits: number;
  status: EntityStatus | string;
}

export type UpdateMajorRequest = CreateMajorRequest;

export interface MajorQueryParams extends BaseQueryParams {
  curriculumId?: number | null;
  majorMasterId?: number | null;
  status?: EntityStatus | string | null;
}
