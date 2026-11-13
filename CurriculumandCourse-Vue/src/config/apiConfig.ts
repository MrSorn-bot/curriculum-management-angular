const trimTrailingSlashes = (value: string) => value.replace(/\/+$/, '')

const configuredApiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim()
const configuredBackendOrigin = import.meta.env.VITE_BACKEND_ORIGIN?.trim()

/**
 * API root used by the application's sole Axios instance. The Vite base path
 * keeps requests under the same subfolder as the deployed frontend.
 */
export const apiBaseUrl = configuredApiBaseUrl || `${import.meta.env.BASE_URL}api`

/**
 * Backend origin for absolute static-file URLs.  Leave it empty when static
 * files should be served through the same-origin Vite proxy.
 */
export const backendOrigin = configuredBackendOrigin
  ? trimTrailingSlashes(configuredBackendOrigin)
  : ''

const absoluteUrlPattern = /^https?:\/\//i

/**
 * Resolves a backend path returned by the API without hard-coding a host.
 * Absolute URLs pass through unchanged; relative URLs use the configured
 * backend origin, or use the Vite base path for same-origin static files.
 */
export const resolveBackendUrl = (path?: string | null): string => {
  if (!path) return ''
  if (absoluteUrlPattern.test(path)) return path

  const relativePath = path.replace(/^\/+/, '')
  return backendOrigin
    ? `${backendOrigin}/${relativePath}`
    : `${import.meta.env.BASE_URL}${relativePath}`
}
