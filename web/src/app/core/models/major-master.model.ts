import type { BaseQueryParams, EntityStatus } from './common.model';
export interface MajorMaster {
  majorMasterId: number;
  nameTh: string;
  nameEn: string | null;
  description: string | null;
  status: EntityStatus | string;
}
export type SaveMajorMasterRequest = Omit<MajorMaster, 'majorMasterId'>;
export interface MajorMasterQueryParams extends BaseQueryParams {
  status?: EntityStatus | string | null;
}
