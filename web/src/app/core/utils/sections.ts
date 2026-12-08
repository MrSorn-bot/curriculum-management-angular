/**
 * Each area of the app has its own colour, the same on the browsing site and the management
 * screens. Layouts put the section on `data-section`; `styles.css` maps it to the `brand-*` colours.
 */
export type AppSection =
  | 'overview'
  | 'curriculum'
  | 'course'
  | 'short-course'
  | 'transfer'
  | 'lecturer'
  | 'master'
  | 'admin';

/** Checked in order, so more specific prefixes come before broader ones. */
const SECTION_PREFIXES: readonly (readonly [string, AppSection])[] = [
  ['/browse/curriculums', 'curriculum'],
  ['/browse/courses', 'course'],
  ['/browse/short-courses', 'short-course'],
  ['/browse/course-comparisons', 'transfer'],
  ['/browse/lecturers', 'lecturer'],
  ['/browse', 'overview'],
  ['/dashboard', 'overview'],
  ['/profile', 'overview'],
  ['/curriculums', 'curriculum'],
  ['/majors', 'curriculum'],
  ['/component-groups', 'curriculum'],
  ['/component-courses', 'curriculum'],
  ['/courses', 'course'],
  ['/course-code-requests', 'course'],
  ['/similarity-check', 'course'],
  ['/short-course-transfers', 'short-course'],
  ['/curriculum-transfers', 'transfer'],
  ['/lecturers', 'lecturer'],
  ['/major-masters', 'master'],
  ['/component-types', 'master'],
  ['/group-types', 'master'],
  ['/admin', 'admin'],
];

/** Section of a router URL, or null for pages outside every section (they keep the default blue). */
export function sectionForUrl(url: string): AppSection | null {
  const path = url.split(/[?#]/)[0];
  for (const [prefix, section] of SECTION_PREFIXES) {
    if (path === prefix || path.startsWith(`${prefix}/`)) return section;
  }
  return null;
}
