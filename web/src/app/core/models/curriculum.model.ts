import type { BaseQueryParams, EntityStatus } from './common.model';

export type DegreeLevel = 'BACHELOR' | 'MASTER' | 'DOCTORATE';

/** หลักสูตรใหม่ / หลักสูตรปรับปรุง */
export type CurriculumType = 'NEW' | 'REVISED';

export interface Curriculum {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumNameEn: string | null;
  curriculumYear: number;
  curriculumType: CurriculumType;
  startAcademicYear: number;
  councilApprovalDate: string | null;
  degreeLevel: DegreeLevel;
  degreeNameTh: string | null;
  degreeNameEn: string | null;
  degreeAbbrTh: string | null;
  degreeAbbrEn: string | null;
  status: EntityStatus | string;
  description: string | null;
  tqf2FilePaths: string | null;
}

export interface CreateCurriculumRequest {
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumNameEn?: string | null;
  curriculumYear: number;
  curriculumType: CurriculumType;
  startAcademicYear: number;
  councilApprovalDate?: string | null;
  degreeLevel: DegreeLevel;
  degreeNameTh?: string | null;
  degreeNameEn?: string | null;
  degreeAbbrTh?: string | null;
  degreeAbbrEn?: string | null;
  status: EntityStatus | string;
  description?: string | null;
}

export type UpdateCurriculumRequest = CreateCurriculumRequest;

export interface CurriculumQueryParams extends BaseQueryParams {
  year?: number | null;
  degreeLevel?: DegreeLevel | null;
  status?: EntityStatus | string | null;
}
