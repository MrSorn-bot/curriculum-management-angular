/**
 * Path the app is served under, taken from `<base href>`, without a trailing slash.
 * `''` when served at the site root (dev server, tests); e.g. `/cs67/angular/s16/angular-curriculum-management`
 * in production, where the build sets `baseHref`. Root-relative URLs (`/api`, `/uploads`) must be
 * prefixed with it, because the browser resolves them against the site root, not against `<base href>`.
 */
export const BASE_PATH = readBasePath();

function readBasePath(): string {
  if (typeof document === 'undefined') return '';
  return new URL(document.baseURI).pathname.replace(/\/+$/, '');
}
