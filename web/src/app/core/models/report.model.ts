import type { BaseQueryParams, EntityStatus } from './common.model';
import type { CurriculumType } from './curriculum.model';

export interface ReportQueryParams extends BaseQueryParams {
  status?: EntityStatus | null;
  curriculumId?: number | null;
  majorId?: number | null;
  majorMasterId?: number | null;
  courseCategoryId?: number | null;
  year?: number | null;
  degreeLevel?: 'BACHELOR' | 'MASTER' | 'DOCTORATE' | null;
  courseId?: number | null;
  curriculumTransferId?: number | null;
  shortCourseTransferId?: number | null;
  sourceCourseId?: number | null;
  targetCourseId?: number | null;
}

export interface CurriculumContext {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear: number;
}

export interface ReportMajor {
  majorId: number;
  majorNameTh: string;
  majorNameEn?: string | null;
  status: string;
  majorCode: string;
  minTotalCredits: number;
}

export interface CurriculumReportItem extends CurriculumContext {
  curriculumNameEn?: string | null;
  curriculumType: CurriculumType;
  degreeLevel: string;
  degreeNameTh?: string | null;
  status: string;
  startAcademicYear: number;
  degreeNameEn?: string | null;
  degreeAbbrTh?: string | null;
  degreeAbbrEn?: string | null;
  description?: string | null;
  majors: ReportMajor[];
}

export interface CourseReportItem {
  courseId: number;
  courseCode?: string | null;
  reportCourseCode: string;
  courseNameTh: string;
  courseNameEn?: string | null;
  credit: number;
  lectureHours: number;
  practiceHours: number;
  courseType: number;
  courseCategoryNameTh: string;
  majorMasterId?: number | null;
  majorMasterNameTh?: string | null;
  status: string;
  curriculums: CurriculumContext[];
  courseYear?: number | null;
  selfStudyHours: number;
  descriptionTh?: string | null;
  descriptionEn?: string | null;
}

export interface ShortCourseTransferItemReport {
  shortCourseTransferId: number;
  targetCourseId: number;
  targetCourseCode: string;
  targetCourseNameTh: string;
  targetCourseNameEn?: string | null;
  targetCourseCategoryNameTh?: string;
  targetCourseMajorMasterNameTh?: string;
  targetCourseCredit: number;
  transferCredits: number;
  status: string;
}

export interface ShortCourseReportItem {
  courseId: number;
  courseCode?: string | null;
  courseNameTh: string;
  courseNameEn?: string | null;
  descriptionTh?: string | null;
  totalHours: number;
  lectureHours: number;
  practiceHours: number;
  responsibleMajorNameTh?: string | null;
  status: string;
  selfStudyHours: number;
  courseCategoryNameTh: string;
  transferCourses?: ShortCourseTransferItemReport[];
}

export interface CurriculumTransferReportItem {
  curriculumTransferId: number;
  oldCurriculum: CurriculumContext;
  newCurriculum: CurriculumContext;
  comparisonFilePaths?: string | null;
  status: string;
}

export interface CreditTransferCurriculum {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear: number;
  majors: string[];
  componentGroups?: string[];
}

export interface CreditTransferReportItem {
  shortCourseTransferId: number;
  shortCourseId: number;
  shortCourseCode?: string | null;
  shortCourseNameTh: string;
  targetCourseId: number;
  targetCourseCode: string;
  targetCourseNameTh: string;
  targetCourseNameEn?: string | null;
  targetCourseCategoryNameTh?: string;
  targetCourseMajorMasterNameTh?: string;
  transferCredits: number;
  targetCourseCredit: number;
  curriculum?: CurriculumContext | null;
  major?: ReportMajor | null;
  curriculums?: CreditTransferCurriculum[];
  status: string;
}
