import type { BaseQueryParams, EntityStatus } from './common.model';
export interface CourseCategory {
  courseCategoryId: number;
  majorMasterId: number;
  majorMasterCode: string | null;
  majorMasterNameTh: string;
  nameTh: string;
  nameEn: string | null;
  description: string | null;
  sortOrder: number;
  status: EntityStatus | string;
}
export type SaveCourseCategoryRequest = Omit<
  CourseCategory,
  'courseCategoryId' | 'majorMasterCode' | 'majorMasterNameTh' | 'sortOrder'
>;
export interface CourseCategoryQueryParams extends BaseQueryParams {
  majorMasterId?: number | null;
  status?: EntityStatus | string | null;
}
