import type { Course } from '../models';

/** Structurally matches `PieChartItem`; `credits` holds whatever unit the chart is given. */
export interface ShareItem {
  name: string;
  credits: number;
  percentage: number;
}

/** Structurally matches `BarListItem`. */
export interface CountItem {
  label: string;
  hint?: string | null;
  value: number;
}

/** Turns raw counts into pie slices, dropping empty ones; returns [] when everything is zero. */
export function toPieItems(rows: readonly { name: string; value: number }[]): ShareItem[] {
  const total = rows.reduce((sum, row) => sum + row.value, 0);
  if (total === 0) return [];
  return rows
    .filter((row) => row.value > 0)
    .map((row) => ({ name: row.name, credits: row.value, percentage: (row.value / total) * 100 }));
}

/**
 * Category names repeat across major masters (e.g. "วิชาบังคับ"), so courses are grouped by
 * category id and the major master is kept as a hint to tell same-named rows apart.
 */
export function countCoursesByCategory(courses: readonly Course[]): CountItem[] {
  const byCategory = new Map<number, CountItem>();
  for (const course of courses) {
    const row = byCategory.get(course.courseCategoryId);
    if (row) row.value += 1;
    else
      byCategory.set(course.courseCategoryId, {
        label: course.courseCategoryNameTh,
        hint: course.majorMasterNameTh,
        value: 1,
      });
  }
  return [...byCategory.values()];
}

/** Adds one to `key`'s count in a label → count map. */
export function tally(counts: Map<string, number>, key: string): void {
  counts.set(key, (counts.get(key) ?? 0) + 1);
}

/** Label → count map as bar rows. */
export function toCountItems(counts: ReadonlyMap<string, number>): CountItem[] {
  return [...counts.entries()].map(([label, value]) => ({ label, value }));
}
