import type { BaseQueryParams, EntityStatus } from './common.model';

export interface CurriculumTransfer {
  curriculumTransferId: number;
  oldCurriculumId: number;
  oldCurriculumCode: string;
  oldCurriculumNameTh: string;
  oldCurriculumYear: number;
  newCurriculumId: number;
  newCurriculumCode: string;
  newCurriculumNameTh: string;
  newCurriculumYear: number;
  comparisonFilePaths: string | null;
  coursePairCount: number;
  status: EntityStatus | string;
}

export interface CreateCurriculumTransferRequest {
  oldCurriculumId: number;
  newCurriculumId: number;
  status: EntityStatus | string;
}

export type UpdateCurriculumTransferRequest = CreateCurriculumTransferRequest;

export interface CurriculumTransferQueryParams extends BaseQueryParams {
  oldCurriculumId?: number | null;
  newCurriculumId?: number | null;
  status?: EntityStatus | string | null;
}

export interface CurriculumTransferCoursePair {
  curriculumTransferCourseId: number;
  curriculumTransferId: number;
  oldCourseId: number;
  oldCourseCode: string | null;
  oldCourseNameTh: string;
  oldCourseNameEn: string | null;
  oldCourseCredit: number;
  newCourseId: number;
  newCourseCode: string | null;
  newCourseNameTh: string;
  newCourseNameEn: string | null;
  newCourseCredit: number;
  note: string | null;
}

export interface CreateCurriculumTransferCoursePairRequest {
  oldCourseId: number;
  newCourseId: number;
  note?: string | null;
}

export interface CurriculumCourseOption {
  courseId: number;
  courseCode: string | null;
  courseNameTh: string;
  courseNameEn: string | null;
  credit: number;
}

export interface CurriculumTransferCourseOptions {
  oldCourses: CurriculumCourseOption[];
  newCourses: CurriculumCourseOption[];
}
