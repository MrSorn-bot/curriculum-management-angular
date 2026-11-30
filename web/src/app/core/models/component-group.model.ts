import type { BaseQueryParams } from './common.model';

export interface ComponentGroup {
  componentGroupId: number;
  majorId: number;
  majorNameTh: string;
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  componentTypeId: number;
  componentTypeNameTh: string;
  isFreeElective: boolean;
  groupTypeId: number;
  groupTypeNameTh: string;
  minCredits: number;
  sortOrder: number;
}

export interface CreateComponentGroupRequest {
  majorId: number;
  groupTypeId: number;
  minCredits: number;
}

export type UpdateComponentGroupRequest = CreateComponentGroupRequest;

export interface ComponentGroupQueryParams extends BaseQueryParams {
  curriculumId?: number | null;
  majorId?: number | null;
  componentTypeId?: number | null;
  groupTypeId?: number | null;
  sortBy?: 'sortOrder' | 'groupTypeNameTh' | 'componentTypeNameTh' | 'minCredits' | null;
  sortDirection?: 'asc' | 'desc' | null;
}
