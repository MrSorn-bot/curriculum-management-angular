import { ref } from 'vue'
import { isAxiosError } from 'axios'
import { reportService } from '@/services/reportService'
import type { ReportQueryParams } from '@/models/report'

type PdfAction = 'preview' | 'download' | 'print'

const getPdfErrorMessage = async (error: unknown): Promise<string> => {
  if (!isAxiosError(error)) return 'ไม่สามารถสร้าง PDF จากระบบได้'

  const data = error.response?.data

  if (data instanceof Blob) {
    try {
      const text = await data.text()
      if (!text.trim()) return 'ไม่สามารถสร้าง PDF จากระบบได้'

      const payload = JSON.parse(text) as {
        message?: unknown
        detail?: unknown
        title?: unknown
      }

      const message = payload.message ?? payload.detail ?? payload.title
      if (typeof message === 'string' && message.trim()) return message
    } catch {
      try {
        const text = await data.text()
        if (text.trim() && !text.trim().startsWith('<')) return text.trim()
      } catch {
        // Fall through to the status-based message below.
      }
    }
  }

  const status = error.response?.status
  if (status === 401) return 'กรุณาเข้าสู่ระบบใหม่อีกครั้ง'
  if (status === 403) return 'ไม่มีสิทธิ์เข้าถึงรายงานนี้'
  if (status === 404) return 'ไม่พบข้อมูลสำหรับสร้าง PDF'
  if (status && status >= 500) return 'เกิดข้อผิดพลาดจากเซิร์ฟเวอร์ขณะสร้าง PDF'

  return 'ไม่สามารถสร้าง PDF จากระบบได้'
}

export const useReportPdf = () => {
  const pdfLoading = ref(false)
  const pdfError = ref('')

  const openPdf = async (
    path: string,
    params: ReportQueryParams,
    action: PdfAction = 'download',
  ) => {
    pdfLoading.value = true
    pdfError.value = ''

    // Preview/print must open a window during the user's click event.
    // Opening it after await can be blocked by the browser as a popup.
    const popup = action === 'download' ? null : window.open('', '_blank')
    if (popup) popup.opener = null

    try {
      if (action !== 'download' && !popup) {
        throw new Error('PDF_POPUP_BLOCKED')
      }

      const response = await reportService.getPdf(path, params)
      const url = URL.createObjectURL(response.data)

      if (action === 'download') {
        const link = document.createElement('a')
        link.href = url
        link.download = `${path}-report.pdf`
        document.body.appendChild(link)
        link.click()
        link.remove()
      } else if (popup) {
        if (action === 'print') {
          popup.addEventListener(
            'load',
            () => window.setTimeout(() => popup.print(), 100),
            { once: true },
          )
        }

        popup.location.href = url
      }

      window.setTimeout(() => URL.revokeObjectURL(url), 60_000)
    } catch (error) {
      popup?.close()
      pdfError.value =
        error instanceof Error && error.message === 'PDF_POPUP_BLOCKED'
          ? 'เบราว์เซอร์บล็อกหน้าต่าง PDF กรุณาอนุญาต Pop-up สำหรับเว็บไซต์นี้'
          : await getPdfErrorMessage(error)
    } finally {
      pdfLoading.value = false
    }
  }

  return { openPdf, pdfLoading, pdfError }
}
