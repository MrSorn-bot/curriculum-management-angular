<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { resolveBackendUrl } from '@/config/apiConfig'
import { storedFileName } from '@/utils/documentFiles'
import { Download, ExternalLink, FileText, X } from 'lucide-vue-next'

export interface DocumentItem {
  fileName?: string
  filePath: string
  category?: 'tqf2' | 'career' | 'comparison' | string
  categoryLabel?: string
  title?: string
}

const props = withDefaults(
  defineProps<{
    modelValue: boolean
    title?: string
    documents?: DocumentItem[]
    initialFilePath?: string | null
  }>(),
  {
    title: 'ดูเอกสารแนบ',
    documents: () => [],
    initialFilePath: null,
  },
)

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void
}>()

const selectedIndex = ref(0)

watch(
  () => [props.modelValue, props.documents, props.initialFilePath],
  () => {
    if (!props.modelValue || !props.documents?.length) return
    if (props.initialFilePath) {
      const idx = props.documents.findIndex((d) => d.filePath === props.initialFilePath)
      selectedIndex.value = idx >= 0 ? idx : 0
    } else {
      selectedIndex.value = 0
    }
  },
  { immediate: true },
)

const currentDoc = computed<DocumentItem | null>(() => {
  if (!props.documents || !props.documents.length) return null
  return props.documents[selectedIndex.value] ?? props.documents[0] ?? null
})

const currentUrl = computed(() => {
  if (!currentDoc.value?.filePath) return ''
  return resolveBackendUrl(currentDoc.value.filePath)
})

const currentDisplayName = computed(() => {
  if (!currentDoc.value) return ''
  return (
    currentDoc.value.fileName ||
    currentDoc.value.title ||
    storedFileName(currentDoc.value.filePath)
  )
})

const close = () => {
  emit('update:modelValue', false)
}

const handleKeyDown = (e: KeyboardEvent) => {
  if (e.key === 'Escape' && props.modelValue) {
    close()
  }
}

onMounted(() => window.addEventListener('keydown', handleKeyDown))
onUnmounted(() => window.removeEventListener('keydown', handleKeyDown))

const openInNewTab = () => {
  if (!currentUrl.value) return
  window.open(currentUrl.value, '_blank', 'noopener,noreferrer')
}

const downloadCurrent = () => {
  if (!currentUrl.value) return
  const link = document.createElement('a')
  link.href = currentUrl.value
  link.download = currentDisplayName.value
  link.target = '_blank'
  document.body.appendChild(link)
  link.click()
  link.remove()
}

const categoryBadgeClass = (category?: string) => {
  switch (category) {
    case 'tqf2':
      return 'bg-blue-100 text-blue-700 border-blue-200'
    case 'career':
      return 'bg-emerald-100 text-emerald-700 border-emerald-200'
    case 'comparison':
      return 'bg-purple-100 text-purple-700 border-purple-200'
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200'
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="modelValue"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 p-3 sm:p-5 backdrop-blur-sm transition-opacity"
      role="dialog"
      aria-modal="true"
      @click.self="close"
    >
      <div
        class="flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
      >
        <!-- Modal Header -->
        <header
          class="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 bg-slate-50/80 px-5 py-3.5"
        >
          <div class="flex min-w-0 items-center gap-2.5">
            <span
              class="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-blue-100 text-blue-700"
            >
              <FileText :size="20" aria-hidden="true" />
            </span>
            <div class="min-w-0">
              <h2 class="m-0 truncate text-lg font-bold text-slate-900">
                {{ title }}
              </h2>
              <p
                v-if="currentDisplayName"
                class="m-0 truncate text-xs font-medium text-slate-500"
              >
                {{ currentDisplayName }}
              </p>
            </div>
          </div>

          <div class="flex items-center gap-2">
            <button
              v-if="currentUrl"
              type="button"
              class="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm font-semibold text-slate-700 transition hover:bg-slate-50"
              title="เปิดในแท็บใหม่"
              @click="openInNewTab"
            >
              <ExternalLink :size="15" aria-hidden="true" />
              <span class="hidden sm:inline">เปิดแท็บใหม่</span>
            </button>

            <button
              v-if="currentUrl"
              type="button"
              class="inline-flex items-center gap-1.5 rounded-lg bg-blue-600 px-3 py-1.5 text-sm font-semibold text-white transition hover:bg-blue-700"
              title="ดาวน์โหลดไฟล์"
              @click="downloadCurrent"
            >
              <Download :size="15" aria-hidden="true" />
              <span class="hidden sm:inline">ดาวน์โหลด</span>
            </button>

            <button
              type="button"
              class="ml-1 rounded-lg p-1.5 text-slate-400 transition hover:bg-slate-200 hover:text-slate-700"
              title="ปิด"
              @click="close"
            >
              <X :size="20" aria-hidden="true" />
            </button>
          </div>
        </header>

        <!-- Document Selection Tabs (if multiple documents) -->
        <div
          v-if="documents && documents.length > 1"
          class="flex items-center gap-2 overflow-x-auto border-b border-slate-200 bg-slate-100/60 px-4 py-2"
        >
          <span class="shrink-0 text-xs font-semibold text-slate-500">เลือกเอกสาร:</span>
          <button
            v-for="(doc, idx) in documents"
            :key="doc.filePath"
            type="button"
            :class="[
              'inline-flex shrink-0 items-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs font-semibold transition',
              selectedIndex === idx
                ? 'border-blue-600 bg-blue-50 text-blue-800 shadow-sm'
                : 'border-slate-200 bg-white text-slate-600 hover:border-slate-300 hover:bg-slate-50',
            ]"
            @click="selectedIndex = idx"
          >
            <span
              v-if="doc.categoryLabel"
              :class="['rounded px-1.5 py-0.5 text-[10px] font-bold border', categoryBadgeClass(doc.category)]"
            >
              {{ doc.categoryLabel }}
            </span>
            <span class="max-w-[200px] truncate">
              {{ doc.fileName || doc.title || storedFileName(doc.filePath) }}
            </span>
          </button>
        </div>

        <!-- Viewer Body -->
        <main class="relative flex-1 bg-slate-100">
          <div
            v-if="!currentUrl"
            class="flex h-96 flex-col items-center justify-center p-8 text-center text-slate-500"
          >
            <FileText :size="48" class="mb-3 text-slate-300" aria-hidden="true" />
            <p class="m-0 text-base font-semibold text-slate-700">ไม่พบเอกสารที่เลือก</p>
            <p class="mt-1 text-sm text-slate-500">กรุณาตรวจสอบว่ามีไฟล์แนบในระบบหรือไม่</p>
          </div>

          <iframe
            v-else
            :key="currentUrl"
            :src="currentUrl"
            class="h-[68vh] w-full border-0 bg-slate-100"
            title="PDF Document Preview"
          />
        </main>

        <!-- Footer / Fallback notice -->
        <footer
          class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 bg-slate-50 px-5 py-2.5 text-xs text-slate-500"
        >
          <span>
            หากหน้าต่างไม่แสดงเอกสาร PDF สามารถ
            <button
              type="button"
              class="font-semibold text-blue-600 underline hover:text-blue-800"
              @click="openInNewTab"
            >
              เปิดในแท็บใหม่
            </button>
            หรือ
            <button
              type="button"
              class="font-semibold text-blue-600 underline hover:text-blue-800"
              @click="downloadCurrent"
            >
              ดาวน์โหลดไฟล์
            </button>
          </span>

          <button
            type="button"
            class="rounded-lg border border-slate-300 bg-white px-3 py-1 font-semibold text-slate-600 hover:bg-slate-100"
            @click="close"
          >
            ปิดหน้าต่าง
          </button>
        </footer>
      </div>
    </div>
  </Teleport>
</template>
