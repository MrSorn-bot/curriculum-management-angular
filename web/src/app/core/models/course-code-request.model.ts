import type { BaseQueryParams } from './common.model';

export interface CourseCodeRequest {
  courseCodeRequestId: number;
  courseId: number;
  courseCode?: string;
  courseNameTh?: string;
  courseYear: number | null;
  requesterUnit: string | null;
  requestDate: string | null;
  sourceDetail: string | null;
  status: string;
  remark: string | null;
}

export interface CreateCourseCodeRequestRequest {
  courseId: number;
  requesterUnit: string;
  requestDate: string | null;
  sourceDetail: string | null;
  remark: string | null;
}

export type UpdateCourseCodeRequestRequest = CreateCourseCodeRequestRequest;

/** Usage derived automatically from the curriculum structure (course placed in a major). */
export interface CourseCurriculumUsage {
  courseId: number;
  courseCode: string | null;
  courseNameTh: string;
  courseYear: number | null;
  majorId: number;
  majorNameTh: string;
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear: number;
}

export interface CourseCodeRequestQueryParams extends BaseQueryParams {
  courseId?: number | null;
  status?: string | null;
}
