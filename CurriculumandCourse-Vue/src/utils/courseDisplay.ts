import type { CourseType } from '@/models/course'

const PLACEHOLDER_SHORT_COURSE_CODES = new Set(['0', '1', '2'])

export const isPlaceholderShortCourseCode = (courseCode: string | null | undefined) => {
  const normalized = courseCode?.trim()
  return !!normalized && PLACEHOLDER_SHORT_COURSE_CODES.has(normalized)
}

export const shortCourseReference = (
  courseId: number,
  courseCode: string | null | undefined,
) => {
  const normalized = courseCode?.trim()
  return normalized && !isPlaceholderShortCourseCode(normalized)
    ? normalized
    : `#${courseId}`
}

export const shortCourseLabel = (
  courseId: number,
  courseCode: string | null | undefined,
  courseNameTh: string,
) => `${shortCourseReference(courseId, courseCode)} - ${courseNameTh}`

export const courseReference = (
  courseId: number,
  courseCode: string | null | undefined,
  courseType: CourseType,
) => courseType === 1
  ? shortCourseReference(courseId, courseCode)
  : courseCode?.trim() || `#${courseId}`

export const COURSE_TYPE_OPTIONS: { value: CourseType; label: string }[] = [
  { value: 0, label: 'ปกติ' },
  { value: 1, label: 'ระยะสั้น' },
  { value: 2, label: 'ฝึกงาน' },
]

export const courseTypeLabel = (courseType: CourseType) =>
  COURSE_TYPE_OPTIONS.find((option) => option.value === courseType)?.label ?? '-'

/** Default lecture-practice-self-study hours for a new normal course. */
export const DEFAULT_COURSE_HOURS = { lectureHours: 2, practiceHours: 2, selfStudyHours: 5 }

/** Default credit for a new course: internships 6, normal courses 3. */
export const defaultCredit = (courseType: CourseType) => (courseType === 2 ? 6 : 3)

/** Internships record a single hour count instead of lecture/practice/self-study. */
export const usesSingleHours = (courseType: CourseType) => courseType === 2

export const singleHoursLabel = 'จำนวนชั่วโมงฝึกงาน'

/** Heading for the lecture/practice/self-study block: short courses call it "จำนวนชั่วโมง". */
export const hoursSectionLabel = (courseType: CourseType) =>
  courseType === 1 ? 'จำนวนชั่วโมง' : 'ชั่วโมงการเรียนรู้'

export const totalCourseHours = (course: {
  lectureHours: number
  practiceHours: number
  selfStudyHours: number
}) => course.lectureHours + course.practiceHours + course.selfStudyHours

/** Internship hours are stored as practice hours. */
export const internshipHoursFields = (hours: number) => ({
  lectureHours: 0,
  practiceHours: hours,
  selfStudyHours: 0,
})
