import { CourseType, Curriculum, Major } from '../models';

export const ENTITY_STATUSES = [
  { value: 'ACTIVE', label: 'ใช้งาน' },
  { value: 'INACTIVE', label: 'ไม่ใช้งาน' },
] as const;

export const USER_ROLES = [
  { value: 'User', label: 'ผู้ใช้' },
  { value: 'Staff', label: 'เจ้าหน้าที่' },
  { value: 'Admin', label: 'ผู้ดูแลระบบ' },
] as const;

export const LECTURER_ROLE_TYPES = [
  'อาจารย์ผู้รับผิดชอบหลักสูตร',
  'อาจารย์ประจำหลักสูตร',
  'อาจารย์ผู้สอน',
] as const;

export const DEGREE_LEVELS = [
  { value: 'BACHELOR', label: 'ปริญญาตรี' },
  { value: 'MASTER', label: 'ปริญญาโท' },
  { value: 'DOCTORATE', label: 'ปริญญาเอก' },
] as const;

export const CURRICULUM_TYPES = [
  { value: 'NEW', label: 'หลักสูตรใหม่' },
  { value: 'REVISED', label: 'หลักสูตรปรับปรุง' },
] as const;

export const ACADEMIC_RANKS = ['อาจารย์', 'ผู้ช่วยศาสตราจารย์', 'รองศาสตราจารย์', 'ศาสตราจารย์'] as const;

export const COURSE_TYPE_OPTIONS: readonly { value: CourseType; label: string }[] = [
  { value: 0, label: 'ปกติ' },
  { value: 1, label: 'ระยะสั้น' },
  { value: 2, label: 'ฝึกงาน' },
];

export function statusLabel(value: string | null | undefined): string {
  return ENTITY_STATUSES.find((s) => s.value === value)?.label ?? value ?? '-';
}

export function degreeLevelLabel(value: string | null | undefined): string {
  return DEGREE_LEVELS.find((item) => item.value === value)?.label ?? value ?? '-';
}

/** Words some major names start with; a degree carries only the field itself. */
const MAJOR_NAME_PREFIX = /^(?:สาขาวิชา|วิชาเอก|แขนงวิชา|สาขา)\s*/;

/**
 * The degree as it is awarded, with its major: "วท.บ. (วิทยาการคอมพิวเตอร์)".
 * A custom degree name that already ends with its field in brackets is kept as it is.
 */
function degreeWithMajor(
  degree: string | null | undefined,
  majorName: string | null | undefined,
): string {
  const name = degree?.trim() ?? '';
  const major = majorName?.trim().replace(MAJOR_NAME_PREFIX, '') ?? '';
  return !name || !major || name.endsWith(')') ? name : `${name} (${major})`;
}

export type DegreeNames = Pick<
  Curriculum,
  'degreeNameTh' | 'degreeNameEn' | 'degreeAbbrTh' | 'degreeAbbrEn'
>;

/** The curriculum's four degree names written out with one major; a missing name is ''. */
export function fullDegreeNames(
  curriculum: DegreeNames,
  major: Pick<Major, 'majorNameTh' | 'majorNameEn'> | null,
) {
  return {
    nameTh: degreeWithMajor(curriculum.degreeNameTh, major?.majorNameTh),
    abbrTh: degreeWithMajor(curriculum.degreeAbbrTh, major?.majorNameTh),
    nameEn: degreeWithMajor(curriculum.degreeNameEn, major?.majorNameEn),
    abbrEn: degreeWithMajor(curriculum.degreeAbbrEn, major?.majorNameEn),
  };
}

export function roleLabel(value: string | null | undefined): string {
  return USER_ROLES.find((r) => r.value === value)?.label ?? value ?? '-';
}

export function courseTypeLabel(courseType: CourseType | number): string {
  return COURSE_TYPE_OPTIONS.find((option) => option.value === courseType)?.label ?? '-';
}

/** Short courses imported from the old system carry 0/1/2 as a placeholder code. */
const PLACEHOLDER_SHORT_COURSE_CODES = new Set(['0', '1', '2']);

export function isPlaceholderShortCourseCode(courseCode: string | null | undefined): boolean {
  const normalized = courseCode?.trim();
  return !!normalized && PLACEHOLDER_SHORT_COURSE_CODES.has(normalized);
}

export function shortCourseReference(courseId: number, courseCode: string | null | undefined) {
  const normalized = courseCode?.trim();
  return normalized && !isPlaceholderShortCourseCode(normalized) ? normalized : `#${courseId}`;
}

export function courseReference(
  courseId: number,
  courseCode: string | null | undefined,
  courseType: CourseType | number,
): string {
  return courseType === 1
    ? shortCourseReference(courseId, courseCode)
    : courseCode?.trim() || `#${courseId}`;
}

export const DEFAULT_COURSE_HOURS = { lectureHours: 2, practiceHours: 2, selfStudyHours: 5 };

/** Internships default to 6 credits, everything else to 3. */
export function defaultCredit(courseType: CourseType): number {
  return courseType === 2 ? 6 : 3;
}

/** Internships record a single hour count, stored as practice hours. */
export function usesSingleHours(courseType: CourseType | number): boolean {
  return courseType === 2;
}

export function totalCourseHours(course: {
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;
}): number {
  return course.lectureHours + course.practiceHours + course.selfStudyHours;
}

/** "3(2-2-5)" style credit notation used in Thai curriculum documents. */
export function creditNotation(course: {
  credit: number;
  lectureHours: number;
  practiceHours: number;
  selfStudyHours: number;
  courseType?: CourseType | number;
}): string {
  if (course.courseType !== undefined && usesSingleHours(course.courseType)) {
    return `${course.credit} (${course.practiceHours} ชม.)`;
  }
  return `${course.credit}(${course.lectureHours}-${course.practiceHours}-${course.selfStudyHours})`;
}

export function formatThaiDate(value: string | null | undefined): string {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleDateString('th-TH', { year: 'numeric', month: 'short', day: 'numeric' });
}

/** Today in yyyy-MM-dd for `<input type="date">` and DateOnly API fields. */
export function todayIso(): string {
  const now = new Date();
  const offset = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offset).toISOString().slice(0, 10);
}
