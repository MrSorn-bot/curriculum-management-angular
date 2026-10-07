<script setup lang="ts">
import { reactive, watch } from 'vue'
import type { CourseCategory, SaveCourseCategoryRequest } from '@/models/course-category'
import type { MajorMaster } from '@/models/major-master'

const props = defineProps<{
  open: boolean
  master: MajorMaster | null
  editing: CourseCategory | null
  saving: boolean
}>()

const emit = defineEmits<{
  close: []
  save: [payload: SaveCourseCategoryRequest]
}>()

const form = reactive<SaveCourseCategoryRequest>({
  majorMasterId: 0,
  nameTh: '',
  nameEn: null,
  description: null,
  status: 'ACTIVE',
})

const syncForm = () => {
  Object.assign(form, {
    majorMasterId: props.master?.majorMasterId ?? props.editing?.majorMasterId ?? 0,
    nameTh: props.editing?.nameTh ?? '',
    nameEn: props.editing?.nameEn ?? null,
    description: props.editing?.description ?? null,
    status: props.editing?.status ?? 'ACTIVE',
  })
}

watch(() => [props.open, props.editing?.courseCategoryId, props.master?.majorMasterId], () => {
  if (props.open) syncForm()
}, { immediate: true })

const submit = () => {
  if (!form.nameTh.trim()) return
  emit('save', {
    majorMasterId: props.master?.majorMasterId ?? form.majorMasterId,
    nameTh: form.nameTh.trim(),
    nameEn: form.nameEn?.trim() || null,
    description: form.description?.trim() || null,
    status: form.status,
  })
}
</script>

<template>
  <Teleport to="body">
    <div v-if="open" class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="emit('close')">
      <form class="w-full max-w-2xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl" @submit.prevent="submit">
        <header class="flex items-start justify-between gap-4 border-b border-slate-100 px-6 py-5">
          <div>
            <h2 class="m-0 text-xl font-bold text-slate-900">{{ editing ? 'แก้ไขประเภทรายวิชา' : 'เพิ่มประเภทรายวิชา' }}</h2>
            <p class="mt-1 text-base text-slate-500">วิชาเอก / สาขา: <strong class="text-slate-700">{{ master?.nameTh || '-' }}</strong></p>
          </div>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="emit('close')">ปิด</button>
        </header>

        <div class="grid gap-4 px-6 py-5 md:grid-cols-2">
          <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
            ชื่อประเภทภาษาไทย <span class="text-red-600">*</span>
            <input v-model="form.nameTh" required class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </label>
          <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
            ชื่อประเภทภาษาอังกฤษ
            <input v-model="form.nameEn" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </label>
          <label class="grid gap-1.5 text-base font-semibold text-slate-700">
            สถานะ
            <select v-model="form.status" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100">
              <option value="ACTIVE">ใช้งาน</option>
              <option value="INACTIVE">ไม่ใช้งาน</option>
            </select>
          </label>
          <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
            รายละเอียด
            <textarea v-model="form.description" rows="4" class="min-h-24 w-full resize-y rounded-xl border border-slate-300 bg-white px-3 py-2 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
          </label>
        </div>

        <footer class="flex justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4">
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="emit('close')">ยกเลิก</button>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 min-w-28" :disabled="saving || !form.nameTh.trim()">{{ saving ? 'กำลังบันทึก...' : editing ? 'บันทึกการแก้ไข' : 'บันทึก' }}</button>
        </footer>
      </form>
    </div>
  </Teleport>
</template>

