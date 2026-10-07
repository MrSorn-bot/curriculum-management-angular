<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import BrowsePagination from '@/components/BrowsePagination.vue'
import { useAutoFilter } from '@/composables/useAutoFilter'
import type { Course } from '@/models/course'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'
import { courseService } from '@/services/courseService'
import { majorMasterService } from '@/services/majorMasterService'
import { courseCategoryService } from '@/services/courseCategoryService'
import { fetchAllPages } from '@/utils/fetchAllPages'

const props = withDefaults(
  defineProps<{
    courseType?: 0 | 1
    title?: string
    description?: string
    detailBase?: string
  }>(),
  {
    courseType: 0,
    title: 'รายวิชา',
    description: 'ค้นหาและดูรายละเอียดรายวิชาในระบบ',
    detailBase: '/browse/courses',
  },
)

const route = useRoute()
const initialSearch = typeof route.query.search === 'string' ? route.query.search.trim() : ''
const courses = ref<Course[]>([])
const majorMasters = ref<MajorMaster[]>([])
const courseCategories = ref<CourseCategory[]>([])
const search = ref(initialSearch)
const majorMasterId = ref<number | null>(null)
const courseCategoryId = ref<number | null>(null)
const status = ref<string | null>(null)
const courseYear = ref<number | null>(null)
const pageIndex = ref(1)
const pageSize = 20
const totalPages = ref(0)
const totalCount = ref(0)
const loading = ref(false)
const errorMessage = ref('')

const setCourseYear = (event: Event) => {
  const value = (event.target as HTMLInputElement).value
  courseYear.value = value ? Number(value) : null
}

const loadMajorMasters = async () => {
  try {
    majorMasters.value = await fetchAllPages((pageIndex) =>
      majorMasterService.getAll({ pageIndex, pageSize: 100, status: 'ACTIVE' }),
    )
  } catch {
    majorMasters.value = []
  }
}


const loadCourseCategories = async () => {
  courseCategoryId.value = null
  if (!majorMasterId.value) {
    courseCategories.value = []
    return
  }

  try {
    courseCategories.value = await fetchAllPages((pageIndex) =>
      courseCategoryService.getAll({
        majorMasterId: majorMasterId.value,
        pageIndex,
        pageSize: 100,
        status: 'ACTIVE',
      }),
    )
  } catch {
    courseCategories.value = []
  }
}

const loadCourses = async () => {
  loading.value = true
  errorMessage.value = ''
  try {
    const response = await courseService.getAll({
      search: search.value || null,
      majorMasterId: majorMasterId.value,
      courseCategoryId: courseCategoryId.value,
      status: status.value,
      courseYear: courseYear.value,
      courseType: props.courseType,
      pageIndex: pageIndex.value,
      pageSize,
    })
    courses.value = response.data.data
    totalPages.value = response.data.totalPages
    totalCount.value = response.data.totalCount
  } catch {
    courses.value = []
    errorMessage.value = 'ไม่สามารถโหลดข้อมูลได้ กรุณาลองใหม่อีกครั้ง'
  } finally {
    loading.value = false
  }
}

const applyFilter = () => {
  pageIndex.value = 1
  void loadCourses()
}

const changePage = (page: number) => {
  pageIndex.value = page
  void loadCourses()
}

useAutoFilter(search, applyFilter)
watch(majorMasterId, async () => {
  await loadCourseCategories()
  applyFilter()
})
watch([courseCategoryId, status, courseYear], applyFilter)
onMounted(async () => {
  await Promise.all([loadMajorMasters(), loadCourses()])
})
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900">
    <header class="mb-5 flex items-start justify-between gap-5">
      <div>
        <h1
          class="m-0 border-l-4 pl-3.5 text-3xl font-bold text-blue-950"
          :class="courseType === 1 ? 'border-purple-600' : 'border-blue-600'"
        >
          {{ title }}
        </h1>
        <p class="mt-2 mb-0 text-slate-500">{{ description }}</p>
      </div>
    </header>

    <div
      class="mb-5 grid grid-cols-1 gap-3 rounded-xl border border-blue-200 bg-blue-50/70 p-4 md:grid-cols-2 xl:grid-cols-6"
    >
      <input
        v-model="search"
        class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 md:col-span-2"
        type="search"
        placeholder="ค้นหารหัส ชื่อภาษาไทย หรือชื่อภาษาอังกฤษ"
      />
      <input
        class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
        :value="courseYear ?? ''"
        type="number"
        min="2400"
        max="2700"
        placeholder="ปีรายวิชา"
        @input="setCourseYear"
      />
      <select
        v-model="majorMasterId"
        class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
      >
        <option :value="null">ทุกวิชาเอก / สาขา</option>
        <option v-for="major in majorMasters" :key="major.majorMasterId" :value="major.majorMasterId">
          {{ major.nameTh }}
        </option>
      </select>
      <select
        v-model="courseCategoryId"
        class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-400"
        :disabled="!majorMasterId"
      >
        <option :value="null">{{ majorMasterId ? 'ทุกประเภทรายวิชา' : 'เลือกสาขาก่อน' }}</option>
        <option
          v-for="category in courseCategories"
          :key="category.courseCategoryId"
          :value="category.courseCategoryId"
        >
          {{ category.nameTh }}
        </option>
      </select>
      <select
        v-model="status"
        class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
      >
        <option :value="null">ทุกสถานะ</option>
        <option value="ACTIVE">ใช้งาน</option>
        <option value="INACTIVE">ไม่ใช้งาน</option>
      </select>
    </div>

    <div
      v-if="errorMessage"
      class="mb-4 rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-red-700"
    >
      {{ errorMessage }}
    </div>
    <div
      v-if="loading"
      class="rounded-xl border border-blue-200 bg-blue-50 px-5 py-9 text-center text-blue-700"
    >
      กำลังโหลดข้อมูล...
    </div>
    <div
      v-else-if="courses.length === 0"
      class="rounded-xl border border-slate-200 bg-white px-5 py-9 text-center text-slate-500"
    >
      ไม่พบข้อมูล
    </div>
    <div v-else class="grid grid-cols-1 gap-5 md:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
      <article
        v-for="course in courses"
        :key="course.courseId"
        class="flex min-h-48 flex-col rounded-xl border border-slate-200 border-t-4 bg-white p-5 transition hover:shadow-sm"
        :class="
          courseType === 1
            ? 'border-t-purple-600 hover:border-purple-300 hover:bg-purple-50/50'
            : 'border-t-blue-600 hover:border-blue-300 hover:bg-blue-50/50'
        "
      >
        <span
          v-if="courseType === 1"
          class="mb-2.5 inline-flex w-fit rounded-full bg-purple-100 px-2.5 py-1 text-base font-bold text-purple-700"
          >หลักสูตรระยะสั้น</span
        >
        <span
          class="text-base font-bold tracking-wide"
          :class="courseType === 1 ? 'text-purple-700' : 'text-blue-700'"
          >{{ course.courseCode || 'ไม่มีรหัสรายวิชา' }}</span
        >
        <h2 class="mt-2 mb-1 text-xl font-bold text-blue-950">{{ course.courseNameTh }}</h2>
        <div class="text-slate-500">{{ course.courseNameEn || '-' }}</div>
        <p v-if="courseType === 1" class="mt-3 text-slate-500">
          {{ course.descriptionTh || 'ไม่มีรายละเอียด' }}
        </p>
        <div class="my-4 flex flex-wrap gap-x-4 gap-y-2 text-base text-slate-600">
          <span>ปีรายวิชา {{ course.courseYear || '-' }}</span>
          <span v-if="courseType === 0">{{ course.credit }} หน่วยกิต</span>
          <span v-else
            >ชั่วโมง {{ course.lectureHours }}-{{ course.practiceHours }}-{{
              course.selfStudyHours
            }}</span
          >
          <span>{{ course.majorMasterNameTh }} / {{ course.courseCategoryNameTh }}</span>
        </div>
        <div class="mt-auto flex items-center justify-between gap-3 border-t border-slate-100 pt-4">
          <span
            class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold"
            :class="
              course.status === 'ACTIVE' ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'
            "
          >
            {{ course.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
          </span>
          <RouterLink
            class="inline-flex items-center justify-center rounded-lg bg-blue-600 px-3 py-2 font-semibold text-white hover:bg-blue-700"
            :to="`${detailBase}/${course.courseId}`"
            >{{ courseType === 1 ? 'ดูรายละเอียดและการเทียบหน่วยกิต' : 'ดูรายละเอียด' }}</RouterLink
          >
        </div>
      </article>
    </div>

    <BrowsePagination
      :page-index="pageIndex"
      :total-pages="totalPages"
      :total-count="totalCount"
      :loading="loading"
      @change="changePage"
    />
  </section>
</template>
