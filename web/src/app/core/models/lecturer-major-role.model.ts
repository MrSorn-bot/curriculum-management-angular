import type { BaseQueryParams, DateOnlyString } from './common.model';

export interface LecturerMajorRole {
  lecturerMajorRoleId: number;
  lecturerId: number;
  prefixTh?: string | null;
  lecturerNameTh: string;
  lecturerNameEn: string | null;
  academicRank: string | null;
  lecturerImagePath?: string | null;
  lecturerStatus?: string;
  majorId: number;
  majorNameTh: string;
  majorNameEn: string | null;
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  roleType: string;
  startDate: DateOnlyString;
  remark: string | null;
  sortOrder: number;
}

export interface CreateLecturerMajorRoleRequest {
  lecturerId: number;
  majorId: number;
  roleType: string;
  startDate: DateOnlyString;
  remark?: string | null;
}

export type UpdateLecturerMajorRoleRequest = CreateLecturerMajorRoleRequest;

export interface LecturerMajorRoleQueryParams extends BaseQueryParams {
  lecturerId?: number | null;
  majorId?: number | null;
  curriculumId?: number | null;
  roleType?: string | null;
  activeOn?: DateOnlyString | null;
}
