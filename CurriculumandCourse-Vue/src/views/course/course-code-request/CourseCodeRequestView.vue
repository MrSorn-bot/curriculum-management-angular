<script setup lang="ts">
import {
  computed,
  onBeforeUnmount,
  onMounted,
  reactive,
  ref,
  watch,
} from 'vue'
import { isAxiosError } from 'axios'
import { useRoute, useRouter } from 'vue-router'

import { useAuthStore } from '@/stores/auth'
import { useAppConfirm } from '@/composables/useAppConfirm'
import { courseService } from '@/services/courseService'
import { courseCodeRequestService } from '@/services/courseCodeRequestService'
import { majorService } from '@/services/majorService'
import { fetchAllPages } from '@/utils/fetchAllPages'

import type { Course } from '@/models/course'
import type { Major } from '@/models/major'
import type {
  CourseCodeRequest,
  CourseCurriculumUsage,
  CreateCourseCodeRequestRequest,
} from '@/models/course-code-request'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const { confirm } = useAppConfirm()

const canManage = computed(() =>
  (authStore.user?.roles ?? []).some(
    (role) => role === 'Staff' || role === 'Admin',
  ),
)

const contextualCourseId = computed(() => {
  const value = Number(route.query.courseId)

  return Number.isInteger(value) && value > 0
    ? value
    : null
})

const isContextual = computed(
  () => contextualCourseId.value !== null,
)

/* =========================================================
   DATA
========================================================= */

const requests = ref<CourseCodeRequest[]>([])
/* การใช้งานจากโครงสร้างหลักสูตร (รายวิชาที่อยู่ในกลุ่มวิชาของสาขา) – ดึงอัตโนมัติ */
const curriculumUsages = ref<CourseCurriculumUsage[]>([])
const courses = ref<Course[]>([])
const majors = ref<Major[]>([])

const loading = ref(false)
const saving = ref(false)
const errorMessage = ref('')

const isFormOpen = ref(false)
const editingId = ref<number | null>(null)

/* =========================================================
   FILTERS
========================================================= */

/*
  ช่องค้นหารายวิชา
  - พิมพ์เองได้
  - เลือก dropdown ได้
*/
const courseFilterInput = ref('')
const debouncedCourseFilter = ref('')

/*
  ช่องค้นหาหน่วยงาน
  - พิมพ์เองได้
  - เลือก dropdown ได้
  - รายการมาจาก CourseCodeRequest.requesterUnit
*/
const unitFilterInput = ref('')
const debouncedUnitFilter = ref('')

const showCourseDropdown = ref(false)
const showUnitDropdown = ref(false)
const showCoursePickerDropdown = ref(false)

let courseFilterTimer: ReturnType<typeof setTimeout> | undefined
let unitFilterTimer: ReturnType<typeof setTimeout> | undefined
let courseBlurTimer: ReturnType<typeof setTimeout> | undefined
let unitBlurTimer: ReturnType<typeof setTimeout> | undefined
let coursePickerBlurTimer: ReturnType<typeof setTimeout> | undefined

/* =========================================================
   FORM
========================================================= */

const coursePickerKeyword = ref('')

const form = reactive<CreateCourseCodeRequestRequest>({
  courseId: 0,
  requesterUnit: '',
  requestDate: null,
  sourceDetail: null,
  remark: null,
})

/* =========================================================
   HELPERS
========================================================= */

const normalizeSearch = (value: unknown) =>
  String(value ?? '')
    .trim()
    .toLocaleLowerCase('th')
    .replace(/[^\p{L}\p{N}]+/gu, ' ')
    .replace(/\s+/g, ' ')
    .trim()

const getLocalDate = () => {
  const now = new Date()

  return new Date(
    now.getTime() - now.getTimezoneOffset() * 60_000,
  )
    .toISOString()
    .slice(0, 10)
}

const courseLabel = (course: Course) => {
  const code =
    course.courseCode?.trim() || `#${course.courseId}`

  const name =
    course.courseNameTh?.trim() || 'ไม่ระบุชื่อรายวิชา'

  return `${code} - ${name}`
}

const matchesCourseKeyword = (
  course: Course,
  keyword: string,
) => {
  const normalizedKeyword = normalizeSearch(keyword)

  if (!normalizedKeyword) return true

  const searchable = normalizeSearch([
    course.courseCode,
    course.courseNameTh,
    course.courseNameEn,
    course.courseId,
    course.courseYear,
  ].filter(Boolean).join(' '))

  return searchable.includes(normalizedKeyword)
}

/* =========================================================
   SELECTED COURSE
========================================================= */

const selectedCourse = computed(() =>
  courses.value.find(
    (course) =>
      course.courseId === contextualCourseId.value,
  ),
)

const selectedFormCourse = computed(() =>
  courses.value.find(
    (course) => course.courseId === form.courseId,
  ) ?? null,
)

/* =========================================================
   COURSE FILTER DROPDOWN
========================================================= */

const courseFilterOptions = computed(() => {
  const keyword = courseFilterInput.value

  if (!keyword.trim()) {
    return courses.value.slice(0, 20)
  }

  return courses.value
    .filter((course) =>
      matchesCourseKeyword(course, keyword),
    )
    .slice(0, 20)
})

const selectCourseFilter = (course: Course) => {
  const label = courseLabel(course)

  courseFilterInput.value = label
  debouncedCourseFilter.value = normalizeSearch(label)

  showCourseDropdown.value = false
}

const openCourseDropdown = () => {
  if (courseBlurTimer) {
    clearTimeout(courseBlurTimer)
  }

  showCourseDropdown.value = true
}

const closeCourseDropdown = () => {
  courseBlurTimer = setTimeout(() => {
    showCourseDropdown.value = false
  }, 150)
}

/* =========================================================
   UNIT OPTIONS
   มาจาก CourseCodeRequest เท่านั้น
========================================================= */

const unitOptions = computed(() => {
  const values = [
    ...requests.value.map((item) => item.requesterUnit?.trim()),
    ...curriculumUsages.value.map((item) => item.majorNameTh?.trim()),
  ]
    .filter(
      (value): value is string =>
        Boolean(value),
    )

  return [...new Set(values)].sort((a, b) =>
    a.localeCompare(b, 'th'),
  )
})

const requesterUnitOptions = computed(() => {
  const majorNames = majors.value
    .map((major) => major.majorNameTh?.trim())
    .filter((name): name is string => Boolean(name))

  return [...new Set([...unitOptions.value, ...majorNames])]
    .sort((a, b) => a.localeCompare(b, 'th'))
})

const filteredUnitOptions = computed(() => {
  const keyword = normalizeSearch(unitFilterInput.value)

  if (!keyword) {
    return unitOptions.value.slice(0, 20)
  }

  return unitOptions.value
    .filter((unit) =>
      normalizeSearch(unit).includes(keyword),
    )
    .slice(0, 20)
})

const selectUnitFilter = (unit: string) => {
  unitFilterInput.value = unit
  debouncedUnitFilter.value = normalizeSearch(unit)

  showUnitDropdown.value = false
}

const openUnitDropdown = () => {
  if (unitBlurTimer) {
    clearTimeout(unitBlurTimer)
  }

  showUnitDropdown.value = true
}

const closeUnitDropdown = () => {
  unitBlurTimer = setTimeout(() => {
    showUnitDropdown.value = false
  }, 150)
}

/* =========================================================
   DEBOUNCE FILTER
========================================================= */

watch(courseFilterInput, (value) => {
  if (courseFilterTimer) {
    clearTimeout(courseFilterTimer)
  }

  courseFilterTimer = setTimeout(() => {
    debouncedCourseFilter.value =
      normalizeSearch(value)
  }, 350)
})

watch(unitFilterInput, (value) => {
  if (unitFilterTimer) {
    clearTimeout(unitFilterTimer)
  }

  unitFilterTimer = setTimeout(() => {
    debouncedUnitFilter.value =
      normalizeSearch(value)
  }, 350)
})

/* =========================================================
   FILTER TABLE
========================================================= */

/*
  1 แถว = 1 รายวิชา
  - curriculumGroups: หลักสูตร/สาขาที่ใช้รายวิชานี้ (ดึงอัตโนมัติจากโครงสร้างหลักสูตร)
  - requests: หน่วยงานอื่นที่บันทึกเอง
  ถ้ารายวิชาเดิมถูกใช้ซ้ำ จะไม่เพิ่มแถวใหม่ แต่เพิ่มข้อมูลสาขาเข้าไปในแถวเดิม
*/
interface CurriculumUsageGroup {
  curriculumId: number
  curriculumCode: string
  curriculumNameTh: string
  curriculumYear: number
  majorNames: string[]
}

interface CourseUsageRow {
  courseId: number
  courseCode: string | null
  courseNameTh: string | null
  courseYear: number | null
  curriculumGroups: CurriculumUsageGroup[]
  majorCount: number
  requests: CourseCodeRequest[]
}

const usageRows = computed<CourseUsageRow[]>(() => {
  const rows = new Map<number, CourseUsageRow>()

  const rowFor = (
    courseId: number,
    courseCode: string | null | undefined,
    courseNameTh: string | null | undefined,
    courseYear: number | null | undefined,
  ) => {
    let row = rows.get(courseId)
    if (!row) {
      row = {
        courseId,
        courseCode: courseCode ?? null,
        courseNameTh: courseNameTh ?? null,
        courseYear: courseYear ?? null,
        curriculumGroups: [],
        majorCount: 0,
        requests: [],
      }
      rows.set(courseId, row)
    }
    return row
  }

  for (const usage of curriculumUsages.value) {
    const row = rowFor(usage.courseId, usage.courseCode, usage.courseNameTh, usage.courseYear)
    let group = row.curriculumGroups.find((g) => g.curriculumId === usage.curriculumId)
    if (!group) {
      group = {
        curriculumId: usage.curriculumId,
        curriculumCode: usage.curriculumCode,
        curriculumNameTh: usage.curriculumNameTh,
        curriculumYear: usage.curriculumYear,
        majorNames: [],
      }
      row.curriculumGroups.push(group)
    }
    if (!group.majorNames.includes(usage.majorNameTh)) {
      group.majorNames.push(usage.majorNameTh)
      row.majorCount += 1
    }
  }

  for (const item of requests.value) {
    rowFor(item.courseId, item.courseCode, item.courseNameTh, item.courseYear).requests.push(item)
  }

  return [...rows.values()].sort((a, b) =>
    (a.courseCode ?? '').localeCompare(b.courseCode ?? '', 'th'),
  )
})

const rowUnitTexts = (row: CourseUsageRow) => [
  ...row.curriculumGroups.flatMap((g) => [g.curriculumCode, g.curriculumNameTh, ...g.majorNames]),
  ...row.requests.map((r) => r.requesterUnit),
]

const visibleRows = computed(() => {
  const courseKeyword = debouncedCourseFilter.value
  const unitKeyword = debouncedUnitFilter.value

  return usageRows.value.filter((row) => {
    /*
      ถ้าเข้าหน้านี้มาจาก Course โดยตรง
      ให้แสดงเฉพาะ Course นั้น
    */
    if (
      contextualCourseId.value !== null &&
      row.courseId !== contextualCourseId.value
    ) {
      return false
    }

    const courseSearchable = normalizeSearch([
      row.courseCode,
      row.courseNameTh,
      row.courseId,
    ].filter(Boolean).join(' '))

    const matchesCourse =
      !courseKeyword ||
      courseSearchable.includes(courseKeyword)

    const matchesUnit =
      !unitKeyword ||
      rowUnitTexts(row).some((text) => normalizeSearch(text).includes(unitKeyword))

    return matchesCourse && matchesUnit
  })
})

/* =========================================================
   COURSE PICKER IN FORM
========================================================= */

const filteredPickerCourses = computed(() => {
  const keyword = coursePickerKeyword.value

  if (!keyword.trim()) {
    return courses.value.slice(0, 20)
  }

  return courses.value
    .filter((course) =>
      matchesCourseKeyword(course, keyword),
    )
    .slice(0, 20)
})

const openCoursePickerDropdown = () => {
  if (coursePickerBlurTimer) {
    clearTimeout(coursePickerBlurTimer)
  }

  showCoursePickerDropdown.value = true
}

const closeCoursePickerDropdown = () => {
  coursePickerBlurTimer = setTimeout(() => {
    showCoursePickerDropdown.value = false
  }, 150)
}

const selectCourseForForm = (course: Course) => {
  form.courseId = course.courseId
  coursePickerKeyword.value = courseLabel(course)
  showCoursePickerDropdown.value = false
}

const clearSelectedCourse = () => {
  form.courseId = 0
  coursePickerKeyword.value = ''
  showCoursePickerDropdown.value = true
}

/* =========================================================
   LOAD DATA
========================================================= */

const loadCourses = async () => {
  const pageSize = 500
  const loadedCourses: Course[] = []
  let pageIndex = 1
  let totalCount = 0

  do {
    const response = await courseService.getAll({
      courseType: 0,
      pageIndex,
      pageSize,
    })

    loadedCourses.push(...response.data.data)
    totalCount = response.data.totalCount
    pageIndex += 1
  } while (
    loadedCourses.length < totalCount
  )

  courses.value = loadedCourses
}

const loadRequests = async () => {
  loading.value = true
  errorMessage.value = ''

  try {
    /*
      โหลดข้อมูล CourseCodeRequest มาไว้ก่อน
      จากนั้น filter หน้าเว็บด้วย debounce

      ทำให้:
      - ไม่ต้องมีปุ่มค้นหา
      - พิมพ์แล้วกรองได้ทันที
      - dropdown หน่วยงานสร้างจากข้อมูลจริง
    */
    const pageSize = 100
    const loadedRequests: CourseCodeRequest[] = []
    let pageIndex = 1
    let totalCount = 0

    const usagesPromise = courseCodeRequestService.getCurriculumUsages()

    do {
      const response =
        await courseCodeRequestService.getAll({
          pageIndex,
          pageSize,
        })

      loadedRequests.push(...response.data.data)
      totalCount = response.data.totalCount
      pageIndex += 1
    } while (
      loadedRequests.length < totalCount
    )

    requests.value = loadedRequests
    curriculumUsages.value = (await usagesPromise).data
  } catch {
    errorMessage.value =
      'โหลดข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ'
  } finally {
    loading.value = false
  }
}

/* =========================================================
   CLEAR FILTERS
========================================================= */

const clearFilters = () => {
  courseFilterInput.value = ''
  debouncedCourseFilter.value = ''

  unitFilterInput.value = ''
  debouncedUnitFilter.value = ''

  showCourseDropdown.value = false
  showUnitDropdown.value = false
}

/* =========================================================
   FORM
========================================================= */

const resetForm = () => {
  editingId.value = null

  Object.assign(form, {
    courseId:
      contextualCourseId.value ?? 0,

    requesterUnit: '',
    requestDate: getLocalDate(),
    sourceDetail: null,
    remark: null,
  })

  const currentCourse =
    courses.value.find(
      (course) =>
        course.courseId === form.courseId,
    )

  coursePickerKeyword.value =
    currentCourse
      ? courseLabel(currentCourse)
      : ''

  showCoursePickerDropdown.value = false
}

const openCreateForm = () => {
  resetForm()
  isFormOpen.value = true
}

const openEditForm = (
  item: CourseCodeRequest,
) => {
  editingId.value =
    item.courseCodeRequestId

  Object.assign(form, {
    courseId: item.courseId,
    requesterUnit: item.requesterUnit ?? '',
    requestDate:
      item.requestDate?.slice(0, 10) ?? null,
    sourceDetail: item.sourceDetail,
    remark: item.remark,
  })

  const currentCourse =
    courses.value.find(
      (course) =>
        course.courseId === item.courseId,
    )

  coursePickerKeyword.value =
    currentCourse
      ? courseLabel(currentCourse)
      : `${item.courseCode ?? ''} ${
          item.courseNameTh ?? ''
        }`.trim()

  showCoursePickerDropdown.value = false
  isFormOpen.value = true
}

/* =========================================================
   SUBMIT
========================================================= */

const submitForm = async () => {
  errorMessage.value = ''

  if (contextualCourseId.value !== null) {
    form.courseId = contextualCourseId.value
  }

  if (form.courseId <= 0) {
    errorMessage.value =
      'กรุณาเลือกรายวิชา'

    return
  }

  if (!form.requesterUnit.trim()) {
    errorMessage.value =
      'กรุณากรอกคณะ สาขาวิชา หรือหน่วยงานที่นำไปใช้'

    return
  }

  const unitKey = normalizeSearch(form.requesterUnit)
  const alreadyFromCurriculum = curriculumUsages.value.some(
    (usage) =>
      usage.courseId === form.courseId &&
      normalizeSearch(usage.majorNameTh) === unitKey,
  )

  if (alreadyFromCurriculum) {
    errorMessage.value =
      'สาขานี้ใช้รายวิชานี้ในหลักสูตรอยู่แล้ว (ระบบเพิ่มให้อัตโนมัติจากโครงสร้างหลักสูตร)'

    return
  }

  saving.value = true

  try {
    const payload: CreateCourseCodeRequestRequest = {
      courseId: form.courseId,
      requesterUnit:
        form.requesterUnit.trim(),
      requestDate:
        form.requestDate || null,
      sourceDetail:
        form.sourceDetail?.trim() || null,
      remark:
        form.remark?.trim() || null,
    }

    if (editingId.value !== null) {
      await courseCodeRequestService.update(
        editingId.value,
        payload,
      )
    } else {
      await courseCodeRequestService.create(
        payload,
      )
    }

    isFormOpen.value = false

    /*
      โหลดใหม่เพื่อให้:
      - ตาราง update
      - dropdown หน่วยงาน update
      เมื่อมีหน่วยงานใหม่ถูกเพิ่ม
    */
    await loadRequests()
  } catch (error) {
    const message = isAxiosError(error)
      ? error.response?.data?.message
      : null

    errorMessage.value =
      message?.includes(
        'already has a usage record',
      )
        ? 'รายวิชาและหน่วยงานนี้มีข้อมูลการนำไปใช้อยู่แล้ว'
        : 'บันทึกข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ'
  } finally {
    saving.value = false
  }
}

/* =========================================================
   DELETE
========================================================= */

const removeRequest = async (
  id: number,
) => {
  if (!(await confirm('ต้องการลบรายการนี้หรือไม่?'))) {
    return
  }

  try {
    await courseCodeRequestService.remove(id)

    await loadRequests()
  } catch {
    errorMessage.value =
      'ลบข้อมูลการนำรายวิชาไปใช้ไม่สำเร็จ'
  }
}

/* =========================================================
   FORMAT
========================================================= */

const formatDate = (
  value: string | null,
) =>
  value
    ? new Intl.DateTimeFormat(
        'th-TH',
        {
          dateStyle: 'medium',
        },
      ).format(new Date(value))
    : '-'

/* =========================================================
   LIFECYCLE
========================================================= */

onMounted(async () => {
  try {
    const [, , majorItems] = await Promise.all([
      loadCourses(),
      loadRequests(),
      fetchAllPages((pageIndex) =>
        majorService.getAll({ pageIndex, pageSize: 100 }),
      ),
    ])
    majors.value = majorItems
  } catch {
    errorMessage.value =
      'โหลดข้อมูลสำหรับหน้านี้ไม่สำเร็จ'
  }
})

onBeforeUnmount(() => {
  if (courseFilterTimer) {
    clearTimeout(courseFilterTimer)
  }

  if (unitFilterTimer) {
    clearTimeout(unitFilterTimer)
  }

  if (courseBlurTimer) {
    clearTimeout(courseBlurTimer)
  }

  if (unitBlurTimer) {
    clearTimeout(unitBlurTimer)
  }

  if (coursePickerBlurTimer) {
    clearTimeout(coursePickerBlurTimer)
  }
})
</script>

<template>
  <section class="min-w-0 space-y-6 text-slate-900">
    <!-- Breadcrumb -->
    <nav
      v-if="isContextual"
      class="flex flex-wrap items-center gap-2 text-base text-slate-500"
      aria-label="Breadcrumb"
    >
      <RouterLink
        to="/courses"
        class="font-medium text-blue-600 transition hover:text-blue-700 hover:underline"
      >
        รายวิชา
      </RouterLink>
      <span class="text-slate-300">›</span>
      <span class="font-medium text-slate-700">การนำรายวิชาไปใช้</span>
    </nav>

    <!-- Header -->
    <header class="flex flex-col gap-4 border-b border-slate-200 pb-6 sm:flex-row sm:items-start sm:justify-between">
      <div class="min-w-0">
        <div class="mb-2 inline-flex items-center rounded-full bg-blue-50 px-3 py-1 text-base font-semibold text-blue-700">
          การใช้รายวิชา
        </div>
        <h1 class="text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">
          {{
            isContextual
              ? `การนำรายวิชาไปใช้: ${selectedCourse?.courseCode ?? ''}`
              : 'การนำรายวิชาไปใช้'
          }}
        </h1>
        <p class="mt-2 max-w-3xl text-base leading-7 text-slate-500">
          {{
            isContextual
              ? selectedCourse?.courseNameTh
              : 'บันทึกข้อมูลคณะ สาขาวิชา หรือหน่วยงานที่นำรายวิชาไปใช้'
          }}
        </p>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <button
          v-if="isContextual"
          type="button"
          class="inline-flex items-center justify-center rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-base font-semibold text-slate-700 shadow-sm transition hover:border-slate-400 hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-blue-100"
          @click="router.push('/courses')"
        >
          กลับไปรายวิชา
        </button>

        <button
          v-if="canManage"
          type="button"
          class="inline-flex items-center justify-center rounded-lg bg-blue-600 px-4 py-2.5 text-base font-semibold text-white shadow-sm transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-200 disabled:cursor-not-allowed disabled:opacity-50"
          @click="openCreateForm"
        >
          + เพิ่มการนำไปใช้
        </button>
      </div>
    </header>

    <!-- Filters -->
    <section class="rounded-2xl border border-blue-200 bg-blue-50/70 p-4 shadow-sm sm:p-5">
      <div class="grid grid-cols-1 gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_auto] lg:items-end">
        <!-- Course Combobox -->
        <div v-if="!isContextual" class="relative min-w-0">
          <label class="mb-1.5 block text-base font-semibold text-slate-700">
            ค้นหารหัสหรือชื่อรายวิชา
          </label>

          <div class="relative">
            <input
              v-model="courseFilterInput"
              type="search"
              autocomplete="off"
              placeholder="พิมพ์หรือเลือกรายวิชา"
              class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 pr-11 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
              @focus="openCourseDropdown"
              @blur="closeCourseDropdown"
            />
            <button
              type="button"
              class="absolute right-1.5 top-1/2 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-md text-slate-500 transition hover:bg-slate-100 hover:text-slate-700"
              tabindex="-1"
              aria-label="เปิดรายการรายวิชา"
              @mousedown.prevent="showCourseDropdown = !showCourseDropdown"
            >
              ▾
            </button>
          </div>

          <div
            v-if="showCourseDropdown"
            class="absolute left-0 top-[calc(100%+6px)] z-30 max-h-80 w-full overflow-y-auto rounded-xl border border-slate-200 bg-white p-1.5 shadow-xl"
          >
            <button
              v-for="course in courseFilterOptions"
              :key="course.courseId"
              type="button"
              class="grid w-full gap-0.5 rounded-lg px-3 py-2.5 text-left transition hover:bg-blue-50"
              @mousedown.prevent="selectCourseFilter(course)"
            >
              <strong class="text-base text-blue-700">
                {{ course.courseCode || `#${course.courseId}` }}
              </strong>
              <span class="text-base text-slate-700">{{ course.courseNameTh }}</span>
              <small v-if="course.courseYear" class="text-base text-slate-500">
                ปี {{ course.courseYear }}
              </small>
            </button>

            <div
              v-if="courseFilterOptions.length === 0"
              class="px-3 py-6 text-center text-base text-slate-500"
            >
              ไม่พบรายวิชาที่ตรงกับคำค้นหา
            </div>
          </div>
        </div>

        <!-- Unit Combobox -->
        <div class="relative min-w-0">
          <label class="mb-1.5 block text-base font-semibold text-slate-700">
            ค้นหาหน่วยงาน / สาขา / คณะ
          </label>

          <div class="relative">
            <input
              v-model="unitFilterInput"
              type="search"
              autocomplete="off"
              placeholder="พิมพ์หรือเลือกหน่วยงาน"
              class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 pr-11 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
              @focus="openUnitDropdown"
              @blur="closeUnitDropdown"
            />
            <button
              type="button"
              class="absolute right-1.5 top-1/2 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-md text-slate-500 transition hover:bg-slate-100 hover:text-slate-700"
              tabindex="-1"
              aria-label="เปิดรายการหน่วยงาน"
              @mousedown.prevent="showUnitDropdown = !showUnitDropdown"
            >
              ▾
            </button>
          </div>

          <div
            v-if="showUnitDropdown"
            class="absolute left-0 top-[calc(100%+6px)] z-30 max-h-80 w-full overflow-y-auto rounded-xl border border-slate-200 bg-white p-1.5 shadow-xl"
          >
            <button
              v-for="unit in filteredUnitOptions"
              :key="unit"
              type="button"
              class="block w-full rounded-lg px-3 py-2.5 text-left text-base text-slate-700 transition hover:bg-blue-50 hover:text-blue-800"
              @mousedown.prevent="selectUnitFilter(unit)"
            >
              {{ unit }}
            </button>

            <div
              v-if="filteredUnitOptions.length === 0"
              class="px-3 py-6 text-center text-base text-slate-500"
            >
              ไม่พบหน่วยงานที่ตรงกับคำค้นหา
            </div>
          </div>
        </div>

        <button
          type="button"
          class="inline-flex h-[42px] items-center justify-center rounded-lg border border-slate-300 bg-white px-4 text-base font-semibold text-slate-700 transition hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-blue-100"
          @click="clearFilters"
        >
          ล้างตัวกรอง
        </button>
      </div>

      <div class="mt-4 flex flex-wrap items-center gap-2 text-base text-slate-500">
        <span>แสดง</span>
        <strong class="rounded-md bg-blue-50 px-2 py-0.5 text-blue-700">{{ visibleRows.length }}</strong>
        <span>จาก</span>
        <strong class="font-semibold text-slate-700">{{ usageRows.length }}</strong>
        <span>รายวิชา</span>
      </div>
    </section>

    <div
      v-if="errorMessage"
      class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-base font-medium text-red-700"
    >
      {{ errorMessage }}
    </div>

    <!-- Table -->
    <section class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div class="overflow-x-auto">
        <table class="w-full min-w-[1100px] border-collapse text-base">
          <thead>
            <tr>
              <th class="border-b border-slate-200 px-4 py-3 text-left font-semibold">รหัสรายวิชา</th>
              <th class="border-b border-slate-200 px-4 py-3 text-left font-semibold">ชื่อรายวิชา</th>
              <th class="border-b border-slate-200 px-4 py-3 text-left font-semibold">ปีรายวิชา</th>
              <th class="w-[34%] border-b border-slate-200 px-4 py-3 text-left font-semibold">
                ใช้ในหลักสูตร / สาขา
                <span class="block text-sm font-normal text-slate-500">ดึงอัตโนมัติจากโครงสร้างหลักสูตร</span>
              </th>
              <th class="w-[30%] border-b border-slate-200 px-4 py-3 text-left font-semibold">
                หน่วยงานอื่นที่นำไปใช้
                <span class="block text-sm font-normal text-slate-500">บันทึกเอง</span>
              </th>
            </tr>
          </thead>

          <tbody class="divide-y divide-slate-100">
            <tr v-if="loading">
              <td colspan="5" class="px-4 py-12 text-center text-slate-500">
                กำลังโหลดข้อมูล...
              </td>
            </tr>

            <tr v-else-if="visibleRows.length === 0">
              <td colspan="5" class="px-4 py-12 text-center text-slate-500">
                ไม่พบข้อมูลตามตัวกรอง
              </td>
            </tr>

            <tr
              v-for="row in visibleRows"
              :key="row.courseId"
              class="transition hover:bg-blue-50/40"
            >
              <td class="px-4 py-3 align-top">
                <span class="inline-flex rounded-md bg-blue-50 px-2 py-1 font-bold text-blue-700">
                  {{ row.courseCode || `#${row.courseId}` }}
                </span>
              </td>
              <td class="px-4 py-3 align-top font-medium text-slate-800">
                {{ row.courseNameTh || '-' }}
              </td>
              <td class="whitespace-nowrap px-4 py-3 align-top text-slate-700">
                {{ row.courseYear ?? '-' }}
              </td>

              <!-- Curriculum usage (auto) -->
              <td class="px-4 py-3 align-top">
                <div v-if="row.curriculumGroups.length" class="grid gap-2">
                  <div
                    v-for="group in row.curriculumGroups"
                    :key="group.curriculumId"
                    class="rounded-lg border border-emerald-200 bg-emerald-50/60 px-3 py-2"
                  >
                    <div class="text-sm font-semibold text-emerald-800">
                      {{ group.curriculumCode }} ({{ group.curriculumYear }}) · {{ group.curriculumNameTh }}
                    </div>
                    <div class="mt-1 flex flex-wrap gap-1.5">
                      <span
                        v-for="majorName in group.majorNames"
                        :key="majorName"
                        class="rounded-full bg-white px-2 py-0.5 text-sm text-slate-700 ring-1 ring-emerald-200"
                      >
                        {{ majorName }}
                      </span>
                    </div>
                  </div>
                  <span class="text-sm text-slate-500">รวม {{ row.majorCount }} สาขา</span>
                </div>
                <span v-else class="text-slate-400">-</span>
              </td>

              <!-- Manual usage records -->
              <td class="px-4 py-3 align-top">
                <div v-if="row.requests.length" class="grid gap-2">
                  <div
                    v-for="item in row.requests"
                    :key="item.courseCodeRequestId"
                    class="rounded-lg border border-slate-200 bg-white px-3 py-2"
                  >
                    <div class="flex items-start justify-between gap-2">
                      <div class="min-w-0">
                        <div class="font-medium text-slate-800">{{ item.requesterUnit || '-' }}</div>
                        <div class="text-sm text-slate-500">
                          {{ formatDate(item.requestDate) }}
                          <template v-if="item.remark"> · {{ item.remark }}</template>
                        </div>
                      </div>
                      <div v-if="canManage" class="flex shrink-0 items-center gap-1">
                        <button
                          type="button"
                          class="rounded-md border border-amber-200 bg-amber-50 px-2 py-1 text-sm font-semibold text-amber-700 transition hover:bg-amber-100"
                          @click="openEditForm(item)"
                        >
                          แก้ไข
                        </button>
                        <button
                          type="button"
                          class="rounded-md bg-red-600 px-2 py-1 text-sm font-semibold text-white transition hover:bg-red-700"
                          @click="removeRequest(item.courseCodeRequestId)"
                        >
                          ลบ
                        </button>
                      </div>
                    </div>
                  </div>
                </div>
                <span v-else class="text-slate-400">-</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <!-- Modal -->
    <div
      v-if="isFormOpen"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4 backdrop-blur-[1px]"
      @click.self="isFormOpen = false"
    >
      <form
        class="grid max-h-[90vh] w-full max-w-3xl grid-cols-1 gap-4 overflow-y-auto rounded-2xl border border-slate-200 bg-white p-5 shadow-2xl sm:p-6 md:grid-cols-2"
        @submit.prevent="submitForm"
      >
        <div class="md:col-span-2 flex items-start justify-between gap-4 border-b border-slate-200 pb-4">
          <div>
            <div class="mb-1 text-base font-semibold uppercase tracking-wide text-blue-600">
              การนำรายวิชาไปใช้
            </div>
            <h2 class="text-xl font-bold text-slate-900">
              {{ editingId === null ? 'เพิ่ม' : 'แก้ไข' }}ข้อมูลการนำรายวิชาไปใช้
            </h2>
          </div>
          <button
            type="button"
            class="rounded-lg border border-slate-300 bg-white px-3 py-2 text-base font-semibold text-slate-600 transition hover:bg-slate-50"
            @click="isFormOpen = false"
          >
            ปิด
          </button>
        </div>

        <p
          v-if="isContextual"
          class="md:col-span-2 rounded-xl border border-blue-200 bg-blue-50 px-4 py-3 text-base font-medium text-blue-800"
        >
          {{ selectedCourse?.courseCode }} - {{ selectedCourse?.courseNameTh }}
        </p>

        <!-- Course picker -->
        <div v-if="!isContextual" class="md:col-span-2 grid gap-2">
          <label class="text-base font-semibold text-slate-700">รายวิชา</label>

          <div
            v-if="selectedFormCourse"
            class="flex flex-col gap-3 rounded-xl border border-blue-200 bg-blue-50 p-4 sm:flex-row sm:items-center sm:justify-between"
          >
            <div class="grid min-w-0 gap-1">
              <strong class="text-blue-700">
                {{ selectedFormCourse.courseCode || `#${selectedFormCourse.courseId}` }}
              </strong>
              <span class="truncate text-slate-700">{{ selectedFormCourse.courseNameTh }}</span>
              <small v-if="selectedFormCourse.courseYear" class="text-base text-slate-500">
                ปีรายวิชา {{ selectedFormCourse.courseYear }}
              </small>
            </div>
            <button
              type="button"
              class="rounded-lg border border-blue-200 bg-white px-3 py-2 text-base font-semibold text-blue-700 transition hover:bg-blue-100"
              @click="clearSelectedCourse"
            >
              เปลี่ยน
            </button>
          </div>

          <div v-else class="relative">
            <div class="relative">
              <input
                v-model="coursePickerKeyword"
                type="search"
                autocomplete="off"
                placeholder="พิมพ์หรือเลือกรายวิชา"
                class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 pr-11 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                @focus="openCoursePickerDropdown"
                @blur="closeCoursePickerDropdown"
              />
              <button
                type="button"
                class="absolute right-1.5 top-1/2 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-md text-slate-500 transition hover:bg-slate-100 hover:text-slate-700"
                tabindex="-1"
                aria-label="เปิดรายการรายวิชา"
                @mousedown.prevent="showCoursePickerDropdown = !showCoursePickerDropdown"
              >
                ▾
              </button>
            </div>

            <div
              v-if="showCoursePickerDropdown"
              class="absolute left-0 top-[calc(100%+6px)] z-[70] max-h-80 w-full overflow-y-auto rounded-xl border border-slate-200 bg-white p-1.5 shadow-xl"
            >
              <button
                v-for="course in filteredPickerCourses"
                :key="course.courseId"
                type="button"
                class="flex w-full items-center justify-between gap-3 rounded-lg px-3 py-2.5 text-left transition hover:bg-blue-50"
                @mousedown.prevent="selectCourseForForm(course)"
              >
                <div class="grid min-w-0 gap-0.5">
                  <strong class="text-base text-blue-700">
                    {{ course.courseCode || `#${course.courseId}` }}
                  </strong>
                  <span class="truncate text-base text-slate-700">{{ course.courseNameTh }}</span>
                </div>
                <small v-if="course.courseYear" class="shrink-0 text-base text-slate-500">
                  ปี {{ course.courseYear }}
                </small>
              </button>

              <div
                v-if="filteredPickerCourses.length === 0"
                class="px-3 py-6 text-center text-base text-red-600"
              >
                ไม่พบรายวิชาที่ตรงกับคำค้นหา
              </div>
              <div
                v-else-if="!coursePickerKeyword"
                class="px-3 py-2 text-base text-slate-500"
              >
                เลือกรายวิชาจากรายการ หรือพิมพ์รหัส/ชื่อเพื่อกรอง
              </div>
            </div>
          </div>
        </div>

        <label class="md:col-span-2 grid gap-1.5 text-base font-semibold text-slate-700">
          คณะ / สาขาวิชา / หน่วยงานที่นำไปใช้
          <input
            v-model="form.requesterUnit"
            list="usage-unit-suggestions"
            placeholder="พิมพ์หรือเลือกชื่อหน่วยงาน"
            required
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          />
          <datalist id="usage-unit-suggestions">
            <option v-for="unit in requesterUnitOptions" :key="unit" :value="unit" />
          </datalist>
        </label>

        <label class="grid gap-1.5 text-base font-semibold text-slate-700">
          วันที่ขอ
          <input
            v-model="form.requestDate"
            type="date"
            required
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          />
        </label>

        <div class="hidden md:block" aria-hidden="true"></div>

        <label class="md:col-span-2 grid gap-1.5 text-base font-semibold text-slate-700">
          หมายเหตุ
          <textarea
            v-model="form.remark"
            rows="4"
            class="w-full resize-y rounded-lg border border-slate-300 bg-white px-3 py-2.5 font-normal text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          />
        </label>

        <div class="md:col-span-2 flex flex-wrap items-center justify-end gap-2 border-t border-slate-200 pt-4">
          <button
            type="button"
            class="rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-base font-semibold text-slate-700 transition hover:bg-slate-50"
            @click="isFormOpen = false"
          >
            ยกเลิก
          </button>
          <button
            type="submit"
            :disabled="saving"
            class="rounded-lg bg-blue-600 px-4 py-2.5 text-base font-semibold text-white shadow-sm transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-200 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}
          </button>
        </div>
      </form>
    </div>
  </section>
</template>
