<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import BrowsePagination from '@/components/BrowsePagination.vue'
import CourseStepNavigation from '@/views/course/components/CourseStepNavigation.vue'
import CourseMajorStep from '@/views/course/components/CourseMajorStep.vue'
import CourseCategoryStep from '@/views/course/components/CourseCategoryStep.vue'
import { useAutoFilter } from '@/composables/useAutoFilter'
import type { Course } from '@/models/course'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'
import { courseService } from '@/services/courseService'
import { majorMasterService } from '@/services/majorMasterService'
import { courseCategoryService } from '@/services/courseCategoryService'
import { fetchAllPages } from '@/utils/fetchAllPages'
import { singleHoursLabel, totalCourseHours } from '@/utils/courseDisplay'
import './browse.css'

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
const router = useRouter()
const initialSearch = typeof route.query.search === 'string' ? route.query.search.trim() : ''
const courses = ref<Course[]>([])
const majorMasters = ref<MajorMaster[]>([])
const courseCategories = ref<CourseCategory[]>([])
const search = ref(initialSearch)
const masterSearch = ref('')
const majorMasterId = ref<number | null>(null)
const courseCategoryId = ref<number | null>(null)
const status = ref<string | null>(null)
const courseYear = ref<number | null>(null)
const pageIndex = ref(1)
const pageSize = 20
const totalPages = ref(0)
const totalCount = ref(0)
const loading = ref(false)
const loadingMasters = ref(false)
const loadingCategories = ref(false)
const errorMessage = ref('')

const selectedMaster = computed(
  () => majorMasters.value.find((item) => item.majorMasterId === majorMasterId.value) ?? null,
)
const selectedCategory = computed(
  () => courseCategories.value.find((item) => item.courseCategoryId === courseCategoryId.value) ?? null,
)
const currentStep = computed<1 | 2 | 3>(() =>
  !selectedMaster.value ? 1 : !selectedCategory.value ? 2 : 3,
)
const filteredMasters = computed(() => {
  const keyword = masterSearch.value.trim().toLocaleLowerCase('th-TH')
  if (!keyword) return majorMasters.value
  return majorMasters.value.filter((item) =>
    [item.nameTh, item.nameEn ?? ''].some((value) =>
      value.toLocaleLowerCase('th-TH').includes(keyword),
    ),
  )
})

const setCourseYear = (event: Event) => {
  const value = (event.target as HTMLInputElement).value
  courseYear.value = value ? Number(value) : null
}

const loadMajorMasters = async () => {
  loadingMasters.value = true
  try {
    majorMasters.value = await fetchAllPages((pageIndex) =>
      majorMasterService.getAll({ pageIndex, pageSize: 100, status: 'ACTIVE' }),
    )
  } catch {
    majorMasters.value = []
  } finally {
    loadingMasters.value = false
  }
}

const loadCourseCategories = async () => {
  if (!majorMasterId.value) {
    courseCategories.value = []
    return
  }

  loadingCategories.value = true
  try {
    courseCategories.value = await fetchAllPages((pageIndex) =>
      courseCategoryService.getAll({
        majorMasterId: majorMasterId.value,
        pageIndex,
        pageSize: 100,
        status: 'ACTIVE',
      }),
    )
    if (!courseCategories.value.some((item) => item.courseCategoryId === courseCategoryId.value)) {
      courseCategoryId.value = null
    }
  } catch {
    courseCategories.value = []
    courseCategoryId.value = null
  } finally {
    loadingCategories.value = false
  }
}

const loadCourses = async () => {
  if (!courseCategoryId.value) {
    courses.value = []
    totalPages.value = 0
    totalCount.value = 0
    return
  }

  loading.value = true
  errorMessage.value = ''
  try {
    const response = await courseService.getAll({
      search: search.value || null,
      majorMasterId: majorMasterId.value,
      courseCategoryId: courseCategoryId.value,
      status: status.value,
      courseYear: courseYear.value,
      courseType: props.courseType === 1 ? 1 : null,
      excludeShortCourses: props.courseType !== 1,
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

const updateUrl = () =>
  router.replace({
    query: {
      ...route.query,
      search: search.value || undefined,
      majorMasterId: majorMasterId.value ?? undefined,
      courseCategoryId: courseCategoryId.value ?? undefined,
    },
  })

const chooseMajor = async (id: number) => {
  majorMasterId.value = id
  courseCategoryId.value = null
  courseCategories.value = []
  courses.value = []
  pageIndex.value = 1
  await loadCourseCategories()
  await updateUrl()
}

const chooseCategory = async (id: number) => {
  courseCategoryId.value = id
  pageIndex.value = 1
  await loadCourses()
  await updateUrl()
}

const goToMajors = async () => {
  majorMasterId.value = null
  courseCategoryId.value = null
  courseCategories.value = []
  courses.value = []
  pageIndex.value = 1
  await updateUrl()
}

const goToCategories = async () => {
  if (!majorMasterId.value) return
  courseCategoryId.value = null
  courses.value = []
  pageIndex.value = 1
  await updateUrl()
}

useAutoFilter(search, applyFilter)
watch([status, courseYear], applyFilter)
onMounted(async () => {
  await loadMajorMasters()

  const routeMasterId = Number(route.query.majorMasterId)
  const routeCategoryId = Number(route.query.courseCategoryId)
  majorMasterId.value = majorMasters.value.some((item) => item.majorMasterId === routeMasterId)
    ? routeMasterId
    : null

  if (majorMasterId.value) {
    courseCategoryId.value = routeCategoryId > 0 ? routeCategoryId : null
    await loadCourseCategories()
    if (courseCategoryId.value) await loadCourses()
    else if (routeCategoryId > 0) await updateUrl()
  } else if (routeMasterId || routeCategoryId) {
    await updateUrl()
  }
})
</script>

<template>
  <section class="browse-page grid gap-6 text-slate-900" :class="courseType === 1 ? 'short-course-page' : 'course-page'">
    <header class="browse-header">
      <div>
        <p class="browse-eyebrow">ข้อมูลการศึกษา</p>
        <h1 class="browse-page-title">
          {{ title }}
        </h1>
        <p class="browse-page-description">{{ description }}</p>
      </div>
    </header>

    <CourseStepNavigation
      :step="currentStep"
      :master-name="selectedMaster?.nameTh"
      :category-name="selectedCategory?.nameTh"
      @go-major="goToMajors"
      @go-category="goToCategories"
    />

    <nav
      v-if="selectedMaster"
      class="browse-back flex flex-wrap items-center gap-2 text-base text-slate-500"
      aria-label="ตำแหน่งปัจจุบัน"
    >
      <button class="font-medium text-blue-700 hover:underline" type="button" @click="goToMajors">
        {{ title }}
      </button>
      <span aria-hidden="true">/</span>
      <button
        class="font-medium text-blue-700 hover:underline"
        type="button"
        @click="goToCategories"
      >
        {{ selectedMaster.nameTh }}
      </button>
      <template v-if="selectedCategory">
        <span aria-hidden="true">/</span>
        <span class="font-semibold text-slate-700">{{ selectedCategory.nameTh }}</span>
      </template>
    </nav>

    <CourseMajorStep
      v-if="!selectedMaster"
      :items="filteredMasters"
      :loading="loadingMasters"
      :search="masterSearch"
      :can-manage="false"
      @update:search="masterSearch = $event"
      @select="chooseMajor"
    />

    <CourseCategoryStep
      v-else-if="!selectedCategory"
      :master="selectedMaster"
      :items="courseCategories"
      :loading="loadingCategories"
      :can-manage="false"
      @select="chooseCategory"
    />

    <template v-else>
      <section
        v-if="errorMessage"
        class="rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-red-700"
      >
        {{ errorMessage }}
      </section>

      <div class="browse-toolbar course-toolbar">
        <input
          v-model="search"
          class="wide"
          type="search"
          placeholder="ค้นหารหัส ชื่อภาษาไทย หรือชื่อภาษาอังกฤษ"
          aria-label="ค้นหารายวิชา"
        />
        <input
          aria-label="ปีรายวิชา"
          :value="courseYear ?? ''"
          type="number"
          min="2400"
          max="2700"
          placeholder="ปีรายวิชา"
          @input="setCourseYear"
        />
        <select
          v-model="status"
          aria-label="สถานะรายวิชา"
        >
          <option :value="null">ทุกสถานะ</option>
          <option value="ACTIVE">ใช้งาน</option>
          <option value="INACTIVE">ไม่ใช้งาน</option>
        </select>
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
      <div v-else class="browse-results">
      <article
        v-for="course in courses"
        :key="course.courseId"
        class="browse-result-card"
      >
        <span
          v-if="courseType === 1"
          class="mb-2.5 inline-flex w-fit rounded-full bg-purple-100 px-2.5 py-1 text-base font-bold text-purple-700"
          >หลักสูตรระยะสั้น</span
        >
        <span
          v-else-if="course.courseType === 2"
          class="mb-2.5 inline-flex w-fit rounded-full bg-amber-100 px-2.5 py-1 text-base font-bold text-amber-700"
          >ฝึกงาน</span
        >
        <span
          class="result-code"
          >{{ course.courseCode || 'ไม่มีรหัสรายวิชา' }}</span
        >
        <h2>{{ course.courseNameTh }}</h2>
        <div class="text-slate-500">{{ course.courseNameEn || '-' }}</div>
        <p v-if="courseType === 1" class="mt-3 text-slate-500">
          {{ course.descriptionTh || 'ไม่มีรายละเอียด' }}
        </p>
        <div class="result-meta">
          <span>ปีรายวิชา {{ course.courseYear || '-' }}</span>
          <span v-if="course.courseType !== 1">{{ course.credit }} หน่วยกิต</span>
          <span v-if="course.courseType !== 2"
            >{{ course.courseType === 1 ? 'จำนวนชั่วโมง' : 'ชั่วโมง' }} {{ course.lectureHours }}-{{ course.practiceHours }}-{{
              course.selfStudyHours
            }}</span
          >
          <span v-else
            >{{ singleHoursLabel }} {{ totalCourseHours(course) }}</span
          >
          <span>{{ course.majorMasterNameTh }} / {{ course.courseCategoryNameTh }}</span>
        </div>
        <div class="result-footer">
          <span
            class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold"
            :class="
              course.status === 'ACTIVE' ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'
            "
          >
            {{ course.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
          </span>
          <RouterLink
            class="browse-link"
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
    </template>
  </section>
</template>
