<script setup lang="ts">
import { courseReference, courseTypeLabel } from '@/utils/courseDisplay'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'
import type { Course } from '@/models/course'

const props = defineProps<{
  master: MajorMaster
  category: CourseCategory
  items: Course[]
  loading: boolean
  canManage: boolean
  search: string
  status: string
}>()

const emit = defineEmits<{
  'update:search': [value: string]
  'update:status': [value: string]
  create: []
  detail: [course: Course]
  edit: [course: Course]
  delete: [course: Course]
}>()

const statusLabel = (value: string) =>
  value === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน'

const inputClass =
  'min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-base font-normal text-slate-900 shadow-sm outline-none transition placeholder:text-slate-400 hover:border-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-100'

const selectClass =
  'min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-base font-normal text-slate-900 shadow-sm outline-none transition hover:border-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-100'
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-5 text-slate-900">
    <!-- Header -->
    <header
      class="flex flex-col gap-4 border-b border-slate-200 pb-5
             lg:flex-row lg:items-end lg:justify-between"
    >
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">
          {{ master.nameTh }} · {{ category.nameTh }}
        </p>

        <h1 class="m-0 text-2xl font-bold tracking-tight text-slate-950">
          รายวิชา
        </h1>

        <p class="mt-1.5 text-base leading-6 text-slate-500">
          รายการรายวิชาภายใต้ประเภทที่เลือก
        </p>
      </div>

      <button
        v-if="canManage"
        type="button"
        class="inline-flex min-h-11 shrink-0 items-center justify-center
               rounded-xl bg-blue-600 px-5 text-base font-semibold text-white
               shadow-sm transition hover:bg-blue-700
               focus-visible:outline-none focus-visible:ring-4
               focus-visible:ring-blue-200"
        @click="emit('create')"
      >
        + เพิ่มรายวิชา
      </button>
    </header>

    <!-- Context -->
    <section
      class="grid gap-3 rounded-2xl border border-blue-200
             bg-blue-50/50 p-4 shadow-sm sm:grid-cols-2"
    >
      <div
        class="rounded-xl border border-blue-100 bg-white px-4 py-3 shadow-sm"
      >
        <p class="text-base font-semibold text-slate-500">
          วิชาเอก / สาขา
        </p>

        <p class="mt-1 text-base font-semibold text-slate-900">
          {{ master.nameTh }}
        </p>

      </div>

      <div
        class="rounded-xl border border-blue-100 bg-white px-4 py-3 shadow-sm"
      >
        <p class="text-base font-semibold text-slate-500">
          ประเภทรายวิชา
        </p>

        <p class="mt-1 text-base font-semibold text-slate-900">
          {{ category.nameTh }}
        </p>
      </div>
    </section>

    <!-- Search / Filter -->
    <section
      class="rounded-2xl border border-blue-200 bg-blue-50/50
             p-5 shadow-sm"
    >
      <div
        class="grid grid-cols-1 gap-4
               lg:grid-cols-[minmax(0,1fr)_240px]"
      >
        <label class="grid min-w-0 gap-2 text-base font-semibold text-slate-700">
          <span>ค้นหา</span>

          <input
            :value="props.search"
            :class="inputClass"
            type="search"
            placeholder="ค้นหารหัส หรือชื่อรายวิชา"
            @input="
              emit(
                'update:search',
                ($event.target as HTMLInputElement).value,
              )
            "
          />
        </label>

        <label class="grid gap-2 text-base font-semibold text-slate-700">
          <span>สถานะ</span>

          <select
            :value="props.status"
            :class="selectClass"
            @change="
              emit(
                'update:status',
                ($event.target as HTMLSelectElement).value,
              )
            "
          >
            <option value="ALL">ทุกสถานะ</option>
            <option value="ACTIVE">ใช้งาน</option>
            <option value="INACTIVE">ไม่ใช้งาน</option>
          </select>
        </label>
      </div>
    </section>

    <!-- Table -->
    <section
      class="overflow-hidden rounded-2xl border border-slate-200
             bg-white shadow-sm"
    >
      <!-- Loading -->
      <div
        v-if="loading"
        class="px-6 py-14 text-center text-base text-slate-500"
      >
        กำลังโหลดรายวิชา...
      </div>

      <!-- Empty -->
      <div
        v-else-if="!items.length"
        class="px-6 py-14 text-center"
      >
        <p class="text-lg font-semibold text-slate-700">
          ยังไม่มีรายวิชาในประเภทนี้
        </p>

        <p class="mt-1 text-base text-slate-500">
          {{ category.nameTh }} · {{ master.nameTh }}
        </p>

        <button
          v-if="canManage"
          type="button"
          class="mt-5 inline-flex min-h-11 items-center justify-center
                 rounded-xl bg-blue-600 px-5 text-base font-semibold
                 text-white shadow-sm transition hover:bg-blue-700"
          @click="emit('create')"
        >
          + เพิ่มรายวิชา
        </button>
      </div>

      <!-- Data -->
      <div
        v-else
        class="overflow-x-auto"
      >
        <table class="w-full min-w-[1050px] border-collapse">
          <thead class="bg-slate-200">
            <tr>
              <th
                class="w-40 border-b border-slate-300 px-4 py-3
                       text-left text-base font-semibold text-slate-800"
              >
                รหัส
              </th>

              <th
                class="min-w-[240px] border-b border-slate-300
                       px-4 py-3 text-left text-base font-semibold
                       text-slate-800"
              >
                ชื่อรายวิชา
              </th>

              <th
                class="min-w-[240px] border-b border-slate-300
                       px-4 py-3 text-left text-base font-semibold
                       text-slate-800"
              >
                ชื่ออังกฤษ
              </th>

              <th
                class="w-28 border-b border-slate-300 px-4 py-3
                       text-center text-base font-semibold text-slate-800"
              >
                หน่วยกิต
              </th>

              <th
                class="w-36 border-b border-slate-300 px-4 py-3
                       text-center text-base font-semibold text-slate-800"
              >
                สถานะ
              </th>

              <th
                class="w-[270px] border-b border-slate-300 px-4 py-3
                       text-right text-base font-semibold text-slate-800"
              >
                การจัดการ
              </th>
            </tr>
          </thead>

          <tbody class="divide-y divide-slate-200 bg-white">
            <tr
              v-for="course in items"
              :key="course.courseId"
              class="transition hover:bg-blue-50/40"
            >
              <td
                class="px-4 py-3 text-base font-semibold
                       text-blue-700"
              >
                {{
                  courseReference(
                    course.courseId,
                    course.courseCode,
                    course.courseType,
                  )
                }}
              </td>

              <td
                class="px-4 py-3 text-base font-medium
                       text-slate-900"
              >
                {{ course.courseNameTh }}
                <span
                  v-if="course.courseType === 2"
                  class="ml-2 inline-flex rounded-full bg-amber-50 px-2 py-0.5 text-sm font-semibold text-amber-700"
                >
                  {{ courseTypeLabel(course.courseType) }}
                </span>
              </td>

              <td class="px-4 py-3 text-base text-slate-600">
                {{ course.courseNameEn || '-' }}
              </td>

              <td
                class="px-4 py-3 text-center text-base text-slate-700"
              >
                {{ course.credit }}
              </td>

              <td class="px-4 py-3 text-center">
                <span
                  v-if="course.status === 'ACTIVE'"
                  class="inline-flex items-center rounded-full
                         bg-emerald-100 px-3 py-1 text-base
                         font-medium text-emerald-700"
                >
                  {{ statusLabel(course.status) }}
                </span>

                <span
                  v-else
                  class="inline-flex items-center rounded-full
                         bg-slate-100 px-3 py-1 text-base
                         font-medium text-slate-600"
                >
                  {{ statusLabel(course.status) }}
                </span>
              </td>

              <td class="px-4 py-3">
                <div
                  class="flex flex-nowrap items-center justify-end gap-2"
                >
                  <button
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center
                           whitespace-nowrap rounded-xl border
                           border-blue-200 bg-blue-50 px-4 text-base
                           font-semibold text-blue-700 transition
                           hover:bg-blue-100"
                    @click="emit('detail', course)"
                  >
                    ดู
                  </button>

                  <button
                    v-if="canManage"
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center
                           whitespace-nowrap rounded-xl border
                           border-blue-200 bg-white px-4 text-base
                           font-semibold text-blue-700 transition
                           hover:bg-blue-50"
                    @click="emit('edit', course)"
                  >
                    แก้ไข
                  </button>

                  <button
                    v-if="canManage"
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center
                           whitespace-nowrap rounded-xl bg-red-600
                           px-4 text-base font-semibold text-white
                           transition hover:bg-red-700"
                    @click="emit('delete', course)"
                  >
                    ลบ
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </section>
</template>