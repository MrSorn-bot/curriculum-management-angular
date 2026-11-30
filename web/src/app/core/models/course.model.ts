import type { BaseQueryParams, EntityStatus } from './common.model';

/** 0 = ปกติ, 1 = ระยะสั้น, 2 = ฝึกงาน */
export type CourseType = 0 | 1 | 2;

export interface Course {
  courseId: number;

  courseCategoryId: number;
  courseCategoryNameTh: string;
  majorMasterId: number;
  majorMasterCode: string | null;
  majorMasterNameTh: string;

  courseCode: string | null;
  courseNameTh: string;
  courseNameEn: string | null;
  courseYear: number | null;

  credit: number;
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;

  descriptionTh: string | null;
  descriptionEn: string | null;

  status: EntityStatus | string;
  courseType: CourseType;
}

export interface CreateCourseRequest {
  courseCategoryId: number;

  courseCode: string | null;
  courseNameTh: string;
  courseNameEn: string | null;
  courseYear: number | null;

  credit: number;
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;

  descriptionTh: string | null;
  descriptionEn: string | null;

  status: EntityStatus | string;
  courseType: CourseType;
}

export interface UpdateCourseRequest {
  courseCategoryId: number;

  courseCode: string | null;
  courseNameTh: string;
  courseNameEn: string | null;
  courseYear: number | null;

  credit: number;
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;

  descriptionTh: string | null;
  descriptionEn: string | null;

  status: EntityStatus | string;
  courseType: CourseType;
}

export interface CourseQueryParams extends BaseQueryParams {
  majorMasterId?: number | null;
  courseCategoryId?: number | null;
  status?: EntityStatus | string | null;
  courseType?: CourseType | null;
  excludeShortCourses?: boolean | null;
  courseYear?: number | null;
}
