const trimTrailingSlashes = (value: string) => value.replace(/\/+$/, '')

const configuredApiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim()
const configuredBackendOrigin = import.meta.env.VITE_BACKEND_ORIGIN?.trim()

/**
 * API root used by the application's sole Axios instance.  `/api` is the
 * development default so requests stay same-origin and use the Vite proxy.
 */
export const apiBaseUrl = configuredApiBaseUrl || '/api'

/**
 * Backend origin for absolute static-file URLs.  Leave it empty when static
 * files should be served through the same-origin `/uploads` Vite proxy.
 */
export const backendOrigin = configuredBackendOrigin
  ? trimTrailingSlashes(configuredBackendOrigin)
  : ''

const absoluteUrlPattern = /^https?:\/\//i

/**
 * Resolves a backend path returned by the API without hard-coding a host.
 * Absolute URLs pass through unchanged; relative URLs use the configured
 * backend origin, or remain relative to use the Vite/static-host proxy.
 */
export const resolveBackendUrl = (path?: string | null): string => {
  if (!path) return ''
  if (absoluteUrlPattern.test(path)) return path

  const relativePath = path.startsWith('/') ? path : `/${path}`
  return backendOrigin ? `${backendOrigin}${relativePath}` : relativePath
}
