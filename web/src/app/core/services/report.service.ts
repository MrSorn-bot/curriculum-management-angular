import { Injectable, inject } from '@angular/core';

import * as M from '../models';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class ReportApi {
  private readonly api = inject(ApiClient);

  getCurriculumReport(params?: M.ReportQueryParams) {
    return this.api.get<M.PagedResult<M.CurriculumReportItem>>('reports/curriculums', params);
  }
  getCourseReport(params?: M.ReportQueryParams) {
    return this.api.get<M.PagedResult<M.CourseReportItem>>('reports/courses', params);
  }
  getShortCourseReport(params?: M.ReportQueryParams) {
    return this.api.get<M.PagedResult<M.ShortCourseReportItem>>('reports/short-courses', params);
  }
  getCurriculumTransferReport(params?: M.ReportQueryParams) {
    return this.api.get<M.PagedResult<M.CurriculumTransferReportItem>>(
      'reports/curriculum-transfers',
      params,
    );
  }
  getCreditTransferReport(params?: M.ReportQueryParams) {
    return this.api.get<M.PagedResult<M.CreditTransferReportItem>>(
      'reports/credit-transfers',
      params,
    );
  }
  getPdf(reportPath: string, params?: M.ReportQueryParams) {
    return this.api.getBlob(`reports/${reportPath}/pdf`, params);
  }
}

@Injectable({ providedIn: 'root' })
export class UserApi {
  private readonly api = inject(ApiClient);

  getAll(params?: M.UserQueryParams) {
    return this.api.get<M.PagedResult<M.SystemUser>>('Users', params);
  }
  create(payload: M.CreateUserRequest) {
    return this.api.post<M.SystemUser>('Users', payload);
  }
  updateRole(id: string, role: M.UserRole) {
    return this.api.put<M.SystemUser>(`Users/${id}/role`, { role });
  }
  updateStatus(id: string, isActive: boolean) {
    return this.api.put<M.SystemUser>(`Users/${id}/status`, { isActive });
  }
  remove(id: string) {
    return this.api.delete<void>(`Users/${id}`);
  }
}
