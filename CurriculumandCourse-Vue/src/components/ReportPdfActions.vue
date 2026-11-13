<script setup lang="ts">
import { Download, Eye, Printer } from 'lucide-vue-next'

withDefaults(
  defineProps<{
    loading?: boolean
  }>(),
  { loading: false },
)

const emit = defineEmits<{
  preview: []
  print: []
  download: []
}>()
</script>

<template>
  <div class="flex flex-wrap items-center gap-2">
    <button
      class="inline-flex min-h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-3 py-2 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
      type="button"
      title="ดูตัวอย่าง PDF"
      :disabled="loading"
      @click="emit('preview')"
    >
      <Eye :size="16" aria-hidden="true" />
      <span>ตัวอย่าง PDF</span>
    </button>
    <button
      class="inline-flex min-h-11 items-center justify-center gap-2 rounded-lg border border-blue-200 bg-blue-50 px-3 py-2 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50"
      type="button"
      title="พิมพ์ PDF"
      :disabled="loading"
      @click="emit('print')"
    >
      <Printer :size="16" aria-hidden="true" />
      <span>พิมพ์ PDF</span>
    </button>
    <button
      class="inline-flex min-h-11 items-center justify-center gap-2 rounded-lg border border-blue-200 bg-blue-50 px-3 py-2 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50"
      type="button"
      title="ดาวน์โหลด PDF"
      :disabled="loading"
      @click="emit('download')"
    >
      <Download :size="16" aria-hidden="true" />
      <span>{{ loading ? 'กำลังสร้าง PDF...' : 'ดาวน์โหลด PDF' }}</span>
    </button>
  </div>
</template>