import type { BaseQueryParams } from './common.model';

export interface ComponentType {
  componentTypeId: number;
  componentTypeNameTh: string;
  sortOrder: number;
  isCopyAllowed: boolean;
  isFreeElective: boolean;
}

export interface CreateComponentTypeRequest {
  componentTypeNameTh: string;
  isCopyAllowed: boolean;
  isFreeElective: boolean;
}

export type UpdateComponentTypeRequest = CreateComponentTypeRequest;

export interface ComponentTypeQueryParams extends BaseQueryParams {}
