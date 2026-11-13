import { readonly, shallowRef } from 'vue'

export interface AppConfirmOptions {
  title?: string
  message: string
  confirmText?: string
  cancelText?: string
  tone?: 'danger' | 'primary'
}

export interface AppConfirmRequest extends Required<AppConfirmOptions> {
  id: number
}

interface QueuedConfirmation {
  request: AppConfirmRequest
  resolve: (confirmed: boolean) => void
}

const currentRequest = shallowRef<AppConfirmRequest | null>(null)
const queue: QueuedConfirmation[] = []
let nextId = 1
let resolveCurrent: ((confirmed: boolean) => void) | null = null

const showNext = () => {
  if (currentRequest.value || queue.length === 0) return

  const next = queue.shift()!
  currentRequest.value = next.request
  resolveCurrent = next.resolve
}

const confirm = (options: AppConfirmOptions | string): Promise<boolean> =>
  new Promise((resolve) => {
    const normalized = typeof options === 'string' ? { message: options } : options
    queue.push({
      request: {
        id: nextId++,
        title: normalized.title ?? 'ยืนยันการทำรายการ',
        message: normalized.message,
        confirmText: normalized.confirmText ?? 'ยืนยัน',
        cancelText: normalized.cancelText ?? 'ยกเลิก',
        tone: normalized.tone ?? 'danger',
      },
      resolve,
    })
    showNext()
  })

const settle = (id: number, confirmed: boolean) => {
  if (currentRequest.value?.id !== id) return

  const resolve = resolveCurrent
  currentRequest.value = null
  resolveCurrent = null
  resolve?.(confirmed)
  showNext()
}

export const useAppConfirm = () => ({
  request: readonly(currentRequest),
  confirm,
  settle,
})