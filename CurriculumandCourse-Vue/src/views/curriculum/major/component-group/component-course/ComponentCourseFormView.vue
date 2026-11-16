<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { componentGroupService } from '@/services/componentGroupService'
import { componentCourseService } from '@/services/componentCourseService'
import { courseService } from '@/services/courseService'
import { majorMasterService } from '@/services/majorMasterService'
import { useAppAlert } from '@/composables/useAppAlert'
import type { ComponentGroup } from '@/models/component-group'
import type { ComponentCourse } from '@/models/component-course'
import type { Course } from '@/models/course'
import type { MajorMaster } from '@/models/major-master'

const route = useRoute()
const router = useRouter()
const alert = useAppAlert()
const groupId = Number(route.query.componentGroupId) || Number(route.params.componentGroupId) || 0

const group = ref<ComponentGroup | null>(null)
const courses = ref<Course[]>([])
const majorMasters = ref<MajorMaster[]>([])
const existingCourses = ref<ComponentCourse[]>([])
const selectedCourseIds = ref<number[]>([])
const saving = ref(false)
const loading = ref(false)

const search = ref('')
const debouncedSearch = ref('')
const majorMasterId = ref<number | null>(null)
const credit = ref<number | null>(null)
const courseYear = ref<number | null>(null)
const status = ref<string | null>(null)
const showOnlyAvailable = ref(true)
let searchTimer: ReturnType<typeof setTimeout> | undefined

const normalizedCredit = computed(() => {
  if (credit.value === null || credit.value === ('' as unknown as number)) return null
  const value = Number(credit.value)
  return Number.isFinite(value) ? value : null
})

watch(search, (value) => {
  if (searchTimer) clearTimeout(searchTimer)
  searchTimer = setTimeout(() => {
    debouncedSearch.value = value.trim().toLocaleLowerCase('th-TH')
  }, 300)
})

onBeforeUnmount(() => {
  if (searchTimer) clearTimeout(searchTimer)
})

const existingCourseIds = computed(() => new Set(existingCourses.value.map((item) => item.courseId)))
const selectedCourseIdSet = computed(() => new Set(selectedCourseIds.value))

const visibleCourses = computed(() =>
  courses.value.filter((course) => {
    const keyword = debouncedSearch.value
    const searchable = `${course.courseCode ?? ''} ${course.courseNameTh} ${course.courseNameEn ?? ''}`
      .toLocaleLowerCase('th-TH')
    const alreadyAdded = existingCourseIds.value.has(course.courseId)

    return (
      course.courseType !== 1 &&
      (!keyword || searchable.includes(keyword)) &&
      (majorMasterId.value === null || course.majorMasterId === majorMasterId.value) &&
      (normalizedCredit.value === null || course.credit === normalizedCredit.value) &&
      (courseYear.value === null || course.courseYear === courseYear.value) &&
      (status.value === null || course.status === status.value) &&
      (!showOnlyAvailable.value || !alreadyAdded)
    )
  }),
)

const selectedCount = computed(() => selectedCourseIds.value.length)
const selectedCredits = computed(() =>
  selectedCourseIds.value.reduce((total, courseId) => {
    const course = courses.value.find((item) => item.courseId === courseId)
    return total + Number(course?.credit ?? 0)
  }, 0),
)
const currentCredits = computed(() =>
  existingCourses.value.reduce((total, item) => total + Number(item.credit ?? 0), 0),
)
const totalCredits = computed(() => currentCredits.value + selectedCredits.value)
const missingCredits = computed(() =>
  Math.max(Number(group.value?.minCredits ?? 0) - totalCredits.value, 0),
)

const back = () =>
  router.push(groupId ? `/component-groups/${groupId}/courses` : '/component-courses')

const isSelected = (courseId: number) => selectedCourseIdSet.value.has(courseId)
const isAlreadyAdded = (courseId: number) => existingCourseIds.value.has(courseId)

const toggleCourse = (courseId: number, checked: boolean) => {
  if (isAlreadyAdded(courseId)) return
  if (checked) {
    if (!isSelected(courseId)) selectedCourseIds.value.push(courseId)
  } else {
    selectedCourseIds.value = selectedCourseIds.value.filter((id) => id !== courseId)
  }
}

const clearFilters = () => {
  search.value = ''
  debouncedSearch.value = ''
  majorMasterId.value = null
  credit.value = null
  courseYear.value = null
  status.value = null
  showOnlyAvailable.value = true
}

const load = async () => {
  if (!groupId) {
    alert.error('ไม่พบกลุ่มวิชาที่ต้องการ')
    await back()
    return
  }

  loading.value = true
  try {
    const [groupResponse, courseResponse, masterResponse, existingResponse] = await Promise.all([
      componentGroupService.getById(groupId),
      courseService.getAll({ excludeShortCourses: true, pageIndex: 1, pageSize: 500 }),
      majorMasterService.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' }),
      componentCourseService.getAll({ componentGroupId: groupId, pageIndex: 1, pageSize: 500 }),
    ])
    group.value = groupResponse.data
    courses.value = courseResponse.data.data
    majorMasters.value = masterResponse.data.data
    existingCourses.value = existingResponse.data.data
  } catch {
    alert.error('ไม่สามารถโหลดข้อมูลสำหรับเลือกรายวิชาได้')
  } finally {
    loading.value = false
  }
}

const save = async () => {
  if (!selectedCourseIds.value.length) {
    alert.error('กรุณาเลือกรายวิชาอย่างน้อย 1 รายการ')
    return
  }

  saving.value = true
  let added = 0
  try {
    for (const courseId of selectedCourseIds.value) {
      await componentCourseService.create({ componentGroupId: groupId, courseId })
      added += 1
    }
    alert.success(`เพิ่มรายวิชาเข้าสู่กลุ่มสำเร็จ ${added} รายการ`)
    await back()
  } catch {
    alert.error(`เพิ่มได้ ${added} รายการ ก่อนเกิดข้อผิดพลาด กรุณาตรวจสอบรายวิชาที่ซ้ำในสาขานี้`)
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900 [&_input:not([type=checkbox])]:min-h-11 [&_input:not([type=checkbox])]:w-full [&_input:not([type=checkbox])]:rounded-xl [&_input:not([type=checkbox])]:border [&_input:not([type=checkbox])]:border-slate-300 [&_input:not([type=checkbox])]:bg-white [&_input:not([type=checkbox])]:px-3 [&_input:not([type=checkbox])]:text-base [&_input:not([type=checkbox])]:text-slate-900 [&_input:not([type=checkbox])]:outline-none [&_input:not([type=checkbox])]:transition [&_input:not([type=checkbox])]:focus:border-blue-500 [&_input:not([type=checkbox])]:focus:ring-2 [&_input:not([type=checkbox])]:focus:ring-blue-100 [&_select]:min-h-11 [&_select]:w-full [&_select]:rounded-xl [&_select]:border [&_select]:border-slate-300 [&_select]:bg-white [&_select]:px-3 [&_select]:text-base [&_select]:text-slate-900 [&_select]:outline-none [&_select]:transition [&_select]:focus:border-blue-500 [&_select]:focus:ring-2 [&_select]:focus:ring-blue-100">
    <header class="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p class="mb-1 text-base font-semibold text-blue-700">โครงสร้างหลักสูตร</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight">เลือกรายวิชาเข้ากลุ่ม</h1>
        <p class="mt-1.5 text-base text-slate-500">
          เลือกรายวิชาที่มีอยู่แล้วในระบบเพื่อผูกเข้ากับกลุ่มวิชา โดยไม่สร้าง Course ซ้ำ
        </p>
      </div>
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="back">กลับไปหน้ารายวิชาในกลุ่ม</button>
    </header>

    <section v-if="group" class="grid gap-3 rounded-xl border border-blue-200 bg-blue-50/60 p-4 sm:grid-cols-3">
      <div>
        <span class="block text-base font-semibold text-slate-500">กลุ่มวิชา</span>
        <strong class="mt-1 block text-slate-900">{{ group.groupTypeNameTh }}</strong>
      </div>
      <div>
        <span class="block text-base font-semibold text-slate-500">วิชาเอก / สาขา</span>
        <strong class="mt-1 block text-slate-900">{{ group.majorNameTh }}</strong>
      </div>
      <div>
        <span class="block text-base font-semibold text-slate-500">หน่วยกิตขั้นต่ำ</span>
        <strong class="mt-1 block text-slate-900">{{ group.minCredits }} หน่วยกิต</strong>
      </div>
    </section>

    <section class="grid gap-3 rounded-xl border border-blue-200 bg-blue-50/70 p-4 shadow-sm md:grid-cols-2 xl:grid-cols-[2fr_1.35fr_.8fr_1fr_1fr_auto]">
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        ค้นหา
        <input v-model="search" type="search" placeholder="ค้นหารหัสหรือชื่อรายวิชา" />
      </label>
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        วิชาเอก / สาขา
        <select v-model.number="majorMasterId">
          <option :value="null">ทุกวิชาเอก / สาขา</option>
          <option v-for="master in majorMasters" :key="master.majorMasterId" :value="master.majorMasterId">
            {{ master.nameTh }}
          </option>
        </select>
      </label>
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        หน่วยกิต
        <input v-model.number="credit" type="number" min="0" placeholder="ทั้งหมด" />
      </label>
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        ปีรายวิชา
        <input v-model.number="courseYear" type="number" min="2400" max="2700" placeholder="ทั้งหมด" />
      </label>
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        สถานะ
        <select v-model="status">
          <option :value="null">ทุกสถานะ</option>
          <option value="ACTIVE">ใช้งาน</option>
          <option value="INACTIVE">ไม่ใช้งาน</option>
        </select>
      </label>
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50 self-end" type="button" @click="clearFilters">ล้างตัวกรอง</button>
      <label class="flex items-center gap-2 text-base font-medium text-slate-700 md:col-span-2 xl:col-span-full">
        <input v-model="showOnlyAvailable" class="h-4 w-4" type="checkbox" />
        <span>แสดงเฉพาะรายวิชาที่ยังไม่ได้อยู่ในกลุ่มนี้</span>
      </label>
    </section>

    <section class="grid grid-cols-2 gap-3 lg:grid-cols-4">
      <div class="rounded-xl border border-blue-200 bg-blue-50 p-4">
        <span class="block text-base text-slate-500">หน่วยกิตขั้นต่ำ</span>
        <strong class="text-2xl text-blue-900">{{ group?.minCredits ?? '-' }}</strong>
      </div>
      <div class="rounded-xl border border-slate-200 bg-white p-4">
        <span class="block text-base text-slate-500">หน่วยกิตปัจจุบัน</span>
        <strong class="text-2xl">{{ currentCredits }}</strong>
      </div>
      <div class="rounded-xl border border-teal-200 bg-teal-50 p-4">
        <span class="block text-base text-slate-500">เลือกเพิ่ม</span>
        <strong class="text-2xl text-teal-800">{{ selectedCredits }}</strong>
      </div>
      <div class="rounded-xl border border-green-200 bg-green-50 p-4">
        <span class="block text-base text-slate-500">รวมหลังบันทึก</span>
        <strong class="text-2xl text-green-800">{{ totalCredits }}</strong>
      </div>
    </section>

    <p
      class="m-0 rounded-lg px-3 py-2.5 font-semibold"
      :class="missingCredits === 0 ? 'bg-green-50 text-green-700' : 'bg-orange-50 text-orange-700'"
    >
      {{ missingCredits > 0 ? `ยังขาดอีก ${missingCredits} หน่วยกิต` : 'ครบตามหน่วยกิตขั้นต่ำแล้ว' }}
    </p>

    <div class="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
      <table class="w-full min-w-[980px] border-collapse text-left">
        <thead>
          <tr>
            <th class="w-12"></th>
            <th>รหัสรายวิชา</th>
            <th>ชื่อรายวิชา</th>
            <th>วิชาเอก / สาขา</th>
            <th class="w-24">หน่วยกิต</th>
            <th class="w-28">สถานะ</th>
            <th class="w-28">ปีรายวิชา</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="loading"><td colspan="7" class="px-4 py-10 text-center text-slate-500">กำลังโหลดข้อมูล...</td></tr>
          <tr v-else-if="!visibleCourses.length"><td colspan="7" class="px-4 py-10 text-center text-slate-500">ไม่พบรายวิชาตามตัวกรอง</td></tr>
          <tr
            v-for="course in visibleCourses"
            :key="course.courseId"
            :class="isSelected(course.courseId) ? 'bg-blue-50/70' : ''"
          >
            <td>
              <input
                type="checkbox"
                :checked="isSelected(course.courseId)"
                :disabled="isAlreadyAdded(course.courseId)"
                @change="toggleCourse(course.courseId, ($event.target as HTMLInputElement).checked)"
              />
            </td>
            <td><strong>{{ course.courseCode || `#${course.courseId}` }}</strong></td>
            <td>
              <strong class="text-slate-900">{{ course.courseNameTh }}</strong>
              <small v-if="course.courseNameEn" class="mt-1 block text-slate-500">{{ course.courseNameEn }}</small>
            </td>
            <td>
              <div class="font-medium text-slate-800">{{ course.majorMasterNameTh || '-' }}</div>
              <div class="mt-0.5 text-base text-slate-500">{{ course.courseCategoryNameTh || '-' }}</div>
            </td>
            <td>{{ course.credit }}</td>
            <td>
              <span :class="course.status === 'ACTIVE' ? 'status' : 'inactive'">
                {{ course.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
              </span>
            </td>
            <td>
              <span v-if="isAlreadyAdded(course.courseId)" class="badge-neutral">มีอยู่แล้ว</span>
              <span v-else>{{ course.courseYear ?? '-' }}</span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <footer class="sticky bottom-4 z-20 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 bg-white/95 p-4 shadow-lg backdrop-blur">
      <div class="grid gap-0.5">
        <strong>เลือกแล้ว {{ selectedCount }} รายวิชา</strong>
        <span class="text-base text-slate-500">รวม {{ selectedCredits }} หน่วยกิต</span>
      </div>
      <div class="flex gap-2">
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="back">ยกเลิก</button>
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 min-w-36" :disabled="saving || selectedCount === 0" @click="save">
          {{ saving ? 'กำลังบันทึก...' : `บันทึก ${selectedCount} รายวิชา` }}
        </button>
      </div>
    </footer>
  </section>
</template>
