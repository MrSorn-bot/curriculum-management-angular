import { Course } from '../../core/models';

/** Lower-cases Thai/English text and collapses punctuation so "41-223 040" matches "41223040". */
export function normalizeSearch(value: unknown): string {
  return String(value ?? '')
    .trim()
    .toLocaleLowerCase('th')
    .replace(/[^\p{L}\p{N}]+/gu, ' ')
    .replace(/\s+/g, ' ')
    .trim();
}

export function courseLabel(
  course: Pick<Course, 'courseId' | 'courseCode' | 'courseNameTh'>,
): string {
  const code = course.courseCode?.trim() || `#${course.courseId}`;
  const name = course.courseNameTh?.trim() || 'ไม่ระบุชื่อรายวิชา';
  return `${code} - ${name}`;
}
