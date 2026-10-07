import type { BaseQueryParams, EntityStatus } from './common'

export interface Course {
  courseId: number

  courseCategoryId: number
  courseCategoryNameTh: string
  majorMasterId: number
  majorMasterCode: string | null
  majorMasterNameTh: string

  courseCode: string | null
  courseNameTh: string
  courseNameEn: string | null
  courseYear: number | null

  credit: number
  lectureHours: number
  practiceHours: number
  selfStudyHours: number

  descriptionTh: string | null
  descriptionEn: string | null

  status: EntityStatus | string
  courseType: 0 | 1 
}

export interface CreateCourseRequest {
  courseCategoryId: number

  courseCode: string | null
  courseNameTh: string
  courseNameEn: string | null
  courseYear: number | null

  credit: number
  lectureHours: number
  practiceHours: number
  selfStudyHours: number

  descriptionTh: string | null
  descriptionEn: string | null

  status: EntityStatus | string
  courseType: 0 | 1
}

export interface UpdateCourseRequest {
  courseCategoryId: number

  courseCode: string | null
  courseNameTh: string
  courseNameEn: string | null
  courseYear: number | null

  credit: number
  lectureHours: number
  practiceHours: number
  selfStudyHours: number

  descriptionTh: string | null
  descriptionEn: string | null

  status: EntityStatus | string
  courseType: 0 | 1
}

export interface CourseQueryParams extends BaseQueryParams {
  majorMasterId?: number | null
  courseCategoryId?: number | null
  status?: EntityStatus | string | null
  courseType?: 0 | 1 | null
  courseYear?: number | null
}
