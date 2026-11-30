import type { BaseQueryParams, EntityStatus } from './common.model';
import type { CourseType } from './course.model';

export interface ComponentCourse {
  componentGroupId: number;
  courseId: number;
  courseYear: number | null;

  courseCode: string;
  courseNameTh: string;
  courseNameEn: string | null;

  credit: number;
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;

  courseCategoryId: number;
  courseCategoryNameTh: string;
  majorMasterId: number;
  majorMasterNameTh: string;

  courseStatus: EntityStatus | string;
  courseType: CourseType;

  groupTypeId: number;
  groupTypeNameTh: string;
  componentGroupMinCredits: number;

  componentTypeId: number;
  componentTypeNameTh: string;

  majorId: number;
  majorNameTh: string;

  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
}

export interface CreateComponentCourseRequest {
  componentGroupId: number;
  courseId: number;
}

export interface ComponentCourseKey {
  componentGroupId: number;
  courseId: number;
}

export interface ComponentCourseQueryParams extends BaseQueryParams {
  curriculumId?: number | null;
  majorId?: number | null;
  componentTypeId?: number | null;
  groupTypeId?: number | null;
  componentGroupId?: number | null;
  courseId?: number | null;
  courseYear?: number | null;
  majorMasterId?: number | null;
  courseCategoryId?: number | null;
  credit?: number | null;
  status?: EntityStatus | string | null;
  courseType?: CourseType | null;
  sortBy?: 'courseCode' | 'courseNameTh' | 'credit' | 'courseType' | null;
  sortDirection?: 'asc' | 'desc' | null;
}
