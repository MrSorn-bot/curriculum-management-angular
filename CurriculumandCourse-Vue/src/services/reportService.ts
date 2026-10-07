import api from './api'
import type { PagedResult } from '@/models/common'
import type {
  CreditTransferReportItem,
  CourseReportItem,
  CurriculumReportItem,
  CurriculumTransferReportItem,
  ReportQueryParams,
  ShortCourseReportItem,
} from '@/models/report'

const reportsPath = '/reports'

export const reportService = {
  getCurriculumReport(params?: ReportQueryParams) {
    return api.get<PagedResult<CurriculumReportItem>>(`${reportsPath}/curriculums`, { params })
  },
  getCourseReport(params?: ReportQueryParams) {
    return api.get<PagedResult<CourseReportItem>>(`${reportsPath}/courses`, { params })
  },
  getShortCourseReport(params?: ReportQueryParams) {
    return api.get<PagedResult<ShortCourseReportItem>>(`${reportsPath}/short-courses`, { params })
  },
  getCurriculumTransferReport(params?: ReportQueryParams) {
    return api.get<PagedResult<CurriculumTransferReportItem>>(
      `${reportsPath}/curriculum-transfers`,
      { params },
    )
  },
  getCreditTransferReport(params?: ReportQueryParams) {
    return api.get<PagedResult<CreditTransferReportItem>>(`${reportsPath}/credit-transfers`, {
      params,
    })
  },
  getPdf(reportPath: string, params?: ReportQueryParams) {
    return api.get<Blob>(`${reportsPath}/${reportPath}/pdf`, { params, responseType: 'blob' })
  },
}
