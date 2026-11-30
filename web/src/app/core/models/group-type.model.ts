export interface GroupType {
  groupTypeId: number;
  componentTypeId: number;
  componentTypeNameTh: string;
  groupTypeNameTh: string;
  sortOrder: number;
  isCopyAllowed: boolean;
  isCore: boolean;
  effectiveCopyAllowed: boolean;
}

export interface CreateGroupTypeRequest {
  componentTypeId: number;
  groupTypeNameTh: string;
  isCopyAllowed: boolean;
  isCore: boolean;
}

export interface UpdateGroupTypeRequest {
  componentTypeId: number;
  groupTypeNameTh: string;
  isCopyAllowed: boolean;
  isCore: boolean;
}

export interface GroupTypeQueryParams {
  search?: string | null;
  sort?: string | null;
  pageIndex?: number;
  pageSize?: number;
  componentTypeId?: number | null;
}
