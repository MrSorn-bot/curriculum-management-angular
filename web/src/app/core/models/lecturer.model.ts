import type { BaseQueryParams, EntityStatus } from './common.model';

export interface Lecturer {
  lecturerId: number;
  prefixTh: string | null;
  lecturerNameTh: string;
  lecturerNameEn: string | null;
  position: string | null;
  academicRank: string | null;
  email: string | null;
  phone: string | null;
  status: EntityStatus | string;
  imagePath?: string | null;
  roleCount?: number;
  majorCount?: number;
}

export interface CreateLecturerRequest {
  prefixTh?: string | null;
  lecturerNameTh: string;
  lecturerNameEn?: string | null;
  position?: string | null;
  academicRank?: string | null;
  majorId?: number | null;
  roleType?: string | null;
  email?: string | null;
  phone?: string | null;
  status: EntityStatus | string;
}

export type UpdateLecturerRequest = CreateLecturerRequest;

export interface SaveLecturerQualification {
  degreeLevel: string;
  degreeNameTh: string;
  degreeNameEn?: string | null;
  majorFieldTh?: string | null;
  majorFieldEn?: string | null;
  universityNameTh?: string | null;
  universityNameEn?: string | null;
  graduationYear: number;
  remark?: string | null;
}

export interface SaveLecturerMajorRole {
  majorId: number;
  roleType: string;
  startDate: string;
  remark?: string | null;
}

export interface LecturerDetail extends Lecturer {
  qualifications: import('./lecturer-qualification.model').LecturerQualification[];
  majorRoles: import('./lecturer-major-role.model').LecturerMajorRole[];
}

export interface SaveLecturerAggregateRequest extends CreateLecturerRequest {
  qualifications: SaveLecturerQualification[];
  majorRoles: SaveLecturerMajorRole[];
}

export interface LecturerQueryParams extends BaseQueryParams {
  status?: EntityStatus | string | null;
  position?: string | null;
  academicRank?: string | null;
}
