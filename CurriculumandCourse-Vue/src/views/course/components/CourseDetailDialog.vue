<script setup lang="ts">
import type { Course } from '@/models/course'
import { singleHoursLabel, totalCourseHours, usesSingleHours } from '@/utils/courseDisplay'

const props = defineProps<{
  open: boolean
  course: Course | null
  canManage: boolean
}>()

const emit = defineEmits<{
  close: []
  edit: [course: Course]
}>()

const statusLabel = (value: string) => value === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน'
</script>

<template>
  <Teleport to="body">
    <div v-if="open && course" class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="emit('close')">
      <section class="max-h-[90vh] w-full max-w-3xl overflow-auto rounded-2xl border border-slate-200 bg-white shadow-2xl">
        <header class="sticky top-0 flex items-start justify-between gap-4 border-b border-slate-100 bg-white px-6 py-5">
          <div>
            <p class="text-base font-semibold text-blue-700">รายละเอียดรายวิชา</p>
            <h2 class="mt-1 text-xl font-bold text-slate-900">{{ course.courseNameTh }}</h2>
          </div>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('close')">ปิด</button>
        </header>

        <div class="grid gap-4 p-6 sm:grid-cols-2">
          <div class="rounded-xl bg-slate-50 p-4"><span class="text-base font-semibold text-slate-500">วิชาเอก / สาขา</span><strong class="mt-1 block">{{ course.majorMasterNameTh }}</strong></div>
          <div class="rounded-xl bg-slate-50 p-4"><span class="text-base font-semibold text-slate-500">ประเภทรายวิชา</span><strong class="mt-1 block">{{ course.courseCategoryNameTh }}</strong></div>
          <div><span class="text-base text-slate-500">รหัสรายวิชา</span><strong class="mt-1 block">{{ course.courseCode || '-' }}</strong></div>
          <div><span class="text-base text-slate-500">ปีรายวิชา</span><strong class="mt-1 block">{{ course.courseYear || '-' }}</strong></div>
          <div class="sm:col-span-2"><span class="text-base text-slate-500">ชื่อภาษาอังกฤษ</span><strong class="mt-1 block">{{ course.courseNameEn || '-' }}</strong></div>
          <div v-if="course.courseType !== 1"><span class="text-base text-slate-500">หน่วยกิต</span><strong class="mt-1 block">{{ course.credit }}</strong></div>
          <div><span class="text-base text-slate-500">สถานะ</span><strong class="mt-1 block">{{ statusLabel(course.status) }}</strong></div>
          <div v-if="usesSingleHours(course.courseType)"><span class="text-base text-slate-500">{{ singleHoursLabel }}</span><strong class="mt-1 block">{{ totalCourseHours(course) }}</strong></div>
          <template v-else>
            <div><span class="text-base text-slate-500">ทฤษฎี</span><strong class="mt-1 block">{{ course.lectureHours }}</strong></div>
            <div><span class="text-base text-slate-500">ปฏิบัติ</span><strong class="mt-1 block">{{ course.practiceHours }}</strong></div>
            <div><span class="text-base text-slate-500">ศึกษาด้วยตนเอง</span><strong class="mt-1 block">{{ course.selfStudyHours }}</strong></div>
          </template>
          <div class="sm:col-span-2"><span class="text-base text-slate-500">คำอธิบายภาษาไทย</span><p class="mt-1 whitespace-pre-line text-slate-700">{{ course.descriptionTh || '-' }}</p></div>
          <div class="sm:col-span-2"><span class="text-base text-slate-500">คำอธิบายภาษาอังกฤษ</span><p class="mt-1 whitespace-pre-line text-slate-700">{{ course.descriptionEn || '-' }}</p></div>
        </div>

        <footer class="flex justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4">
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('close')">ปิด</button>
          <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('edit', course)">แก้ไขรายวิชา</button>
        </footer>
      </section>
    </div>
  </Teleport>
</template>
