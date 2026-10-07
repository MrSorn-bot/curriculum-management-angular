import { isAxiosError } from 'axios'

export const getApiErrorMessage = (error: unknown, fallback: string): string => {
  if (!isAxiosError<{ message?: unknown; title?: unknown; errors?: Record<string, unknown> }>(error)) return fallback

  const data = error.response?.data
  const message = data?.message ?? data?.title
  return typeof message === 'string' && message.trim() ? message : fallback
}
