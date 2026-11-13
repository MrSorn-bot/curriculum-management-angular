<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useAppAlert } from '@/composables/useAppAlert'
import { useReportPdf } from '@/composables/useReportPdf'
import { getApiErrorMessage } from '@/utils/apiError'
import ReportPdfActions from '@/components/ReportPdfActions.vue'
import { majorMasterService } from '@/services/majorMasterService'
import { courseCategoryService } from '@/services/courseCategoryService'
import { courseService } from '@/services/courseService'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory, SaveCourseCategoryRequest } from '@/models/course-category'
import type { Course } from '@/models/course'
import CourseStepNavigation from './components/CourseStepNavigation.vue'
import CourseMajorStep from './components/CourseMajorStep.vue'
import CourseCategoryStep from './components/CourseCategoryStep.vue'
import CourseListStep from './components/CourseListStep.vue'
import CourseCategoryDialog from './components/CourseCategoryDialog.vue'
import CourseDetailDialog from './components/CourseDetailDialog.vue'
import DeleteConfirmDialog from './components/DeleteConfirmDialog.vue'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const alert = useAppAlert()
const { openPdf, pdfLoading, pdfError } = useReportPdf()
const canManage = computed(() => auth.isStaff)

const masters = ref<MajorMaster[]>([])
const categories = ref<CourseCategory[]>([])
const courses = ref<Course[]>([])
const masterId = ref<number | null>(null)
const categoryId = ref<number | null>(null)
const masterSearch = ref('')
const search = ref('')
const status = ref<'ALL' | 'ACTIVE' | 'INACTIVE'>('ALL')
const loadingMasters = ref(false)
const loadingCategories = ref(false)
const loadingCourses = ref(false)

const categoryDialogOpen = ref(false)
const editingCategory = ref<CourseCategory | null>(null)
const savingCategory = ref(false)
const deletingCategory = ref<CourseCategory | null>(null)

const courseDetailOpen = ref(false)
const selectedCourseDetail = ref<Course | null>(null)
const deletingCourse = ref<Course | null>(null)
const deleting = ref(false)

const master = computed(() => masters.value.find((item) => item.majorMasterId === masterId.value) ?? null)
const selectedCategory = computed(() => categories.value.find((item) => item.courseCategoryId === categoryId.value) ?? null)
const currentStep = computed<1 | 2 | 3>(() => !masterId.value ? 1 : !categoryId.value ? 2 : 3)
const filteredMasters = computed(() => {
  const keyword = masterSearch.value.trim().toLocaleLowerCase('th-TH')
  if (!keyword) return masters.value
  return masters.value.filter((item) =>
    [item.nameTh, item.nameEn ?? ''].some((value) => value.toLocaleLowerCase('th-TH').includes(keyword)),
  )
})

const updateUrl = async () => {
  await router.replace({
    query: {
      majorMasterId: masterId.value ?? undefined,
      courseCategoryId: categoryId.value ?? undefined,
    },
  })
}

const courseReportParams = () => ({
  majorMasterId: masterId.value,
  courseCategoryId: categoryId.value,
  search: search.value.trim() || null,
  status: status.value === 'ALL' ? null : status.value,
})

const previewCoursePdf = () => openPdf('courses', courseReportParams(), 'preview')
const printCoursePdf = () => openPdf('courses', courseReportParams(), 'print')
const downloadCoursePdf = () => openPdf('courses', courseReportParams())

const setCourseStatus = (value: string) => {
  status.value = value === 'ACTIVE' || value === 'INACTIVE' ? value : 'ALL'
}

const loadMasters = async () => {
  loadingMasters.value = true
  try {
    masters.value = (await majorMasterService.getAll({ pageIndex: 1, pageSize: 500, status: 'ACTIVE' })).data.data
  } catch {
    alert.error('ไม่สามารถโหลดข้อมูลวิชาเอก / สาขาได้')
  } finally {
    loadingMasters.value = false
  }
}

const loadCategories = async () => {
  if (!masterId.value) {
    categories.value = []
    return
  }

  loadingCategories.value = true
  try {
    categories.value = (await courseCategoryService.getAll({
      majorMasterId: masterId.value,
      pageIndex: 1,
      pageSize: 500,
    })).data.data

    if (!categories.value.some((item) => item.courseCategoryId === categoryId.value)) {
      categoryId.value = null
      courses.value = []
    }
  } catch {
    alert.error('ไม่สามารถโหลดประเภทรายวิชาได้')
  } finally {
    loadingCategories.value = false
  }
}

const loadCourses = async () => {
  if (!categoryId.value) {
    courses.value = []
    return
  }

  loadingCourses.value = true
  try {
    courses.value = (await courseService.getAll({
      courseCategoryId: categoryId.value,
      excludeShortCourses: true,
      status: status.value === 'ALL' ? null : status.value,
      search: search.value.trim() || null,
      pageIndex: 1,
      pageSize: 500,
    })).data.data
  } catch {
    alert.error('ไม่สามารถโหลดรายวิชาได้')
  } finally {
    loadingCourses.value = false
  }
}

const chooseMaster = async (id: number) => {
  masterId.value = id
  categoryId.value = null
  courses.value = []
  search.value = ''
  status.value = 'ALL'
  await loadCategories()
  await updateUrl()
}

const chooseCategory = async (id: number) => {
  categoryId.value = id
  search.value = ''
  status.value = 'ALL'
  await loadCourses()
  await updateUrl()
}

const resetToMasters = async () => {
  masterId.value = null
  categoryId.value = null
  categories.value = []
  courses.value = []
  search.value = ''
  status.value = 'ALL'
  await updateUrl()
}

const resetToCategories = async () => {
  if (!masterId.value) return
  categoryId.value = null
  courses.value = []
  search.value = ''
  status.value = 'ALL'
  await updateUrl()
}

const openCourse = (course?: Course) => {
  void router.push({
    path: course ? `/courses/${course.courseId}/edit` : '/courses/create',
    query: {
      majorMasterId: masterId.value ?? undefined,
      courseCategoryId: categoryId.value ?? undefined,
    },
  })
}

const showCourseDetail = (course: Course) => {
  selectedCourseDetail.value = course
  courseDetailOpen.value = true
}

const closeCourseDetail = () => {
  courseDetailOpen.value = false
  selectedCourseDetail.value = null
}

const editCourseFromDetail = (course: Course) => {
  closeCourseDetail()
  openCourse(course)
}

const openCategory = (item?: CourseCategory) => {
  editingCategory.value = item ?? null
  categoryDialogOpen.value = true
}

const closeCategoryDialog = () => {
  if (savingCategory.value) return
  categoryDialogOpen.value = false
  editingCategory.value = null
}

const saveCategory = async (payload: SaveCourseCategoryRequest) => {
  if (!payload.nameTh.trim()) {
    alert.error('กรุณากรอกชื่อประเภทรายวิชา')
    return
  }

  savingCategory.value = true
  try {
    if (editingCategory.value) await courseCategoryService.update(editingCategory.value.courseCategoryId, payload)
    else await courseCategoryService.create(payload)

    alert.success(editingCategory.value ? 'แก้ไขประเภทรายวิชาสำเร็จ' : 'เพิ่มประเภทรายวิชาสำเร็จ')
    categoryDialogOpen.value = false
    editingCategory.value = null
    await loadCategories()
  } catch {
    alert.error('บันทึกประเภทรายวิชาไม่สำเร็จ อาจมีชื่อซ้ำในสาขานี้')
  } finally {
    savingCategory.value = false
  }
}

const reorderCategory = async (item: CourseCategory, newOrder: number) => {
  if (newOrder === item.sortOrder) return
  try {
    await courseCategoryService.reorder(item.courseCategoryId, newOrder)
    await loadCategories()
  } catch (error) {
    alert.error(getApiErrorMessage(error, 'จัดลำดับประเภทรายวิชาไม่สำเร็จ'))
    await loadCategories()
  }
}

const closeCategoryDelete = () => {
  if (deleting.value) return
  deletingCategory.value = null
}

const deleteCategory = async () => {
  if (!deletingCategory.value) return
  deleting.value = true
  try {
    await courseCategoryService.remove(deletingCategory.value.courseCategoryId)
    alert.success('ลบประเภทรายวิชาสำเร็จ')
    deletingCategory.value = null
    await loadCategories()
  } catch {
    alert.error('ไม่สามารถลบประเภทที่มีรายวิชาใช้งานอยู่ได้')
  } finally {
    deleting.value = false
  }
}

const closeCourseDelete = () => {
  if (deleting.value) return
  deletingCourse.value = null
}

const deleteCourse = async () => {
  if (!deletingCourse.value) return
  deleting.value = true
  try {
    await courseService.remove(deletingCourse.value.courseId)
    alert.success('ลบรายวิชาสำเร็จ')
    deletingCourse.value = null
    await loadCourses()
  } catch {
    alert.error('ไม่สามารถลบรายวิชาที่ถูกใช้งานอยู่ได้')
  } finally {
    deleting.value = false
  }
}

let searchTimer: ReturnType<typeof setTimeout> | undefined
watch([search, status], () => {
  if (!categoryId.value) return
  if (searchTimer) clearTimeout(searchTimer)
  searchTimer = setTimeout(() => void loadCourses(), 250)
})

const handleKeydown = (event: KeyboardEvent) => {
  if (event.key !== 'Escape') return
  if (deletingCourse.value) closeCourseDelete()
  else if (deletingCategory.value) closeCategoryDelete()
  else if (courseDetailOpen.value) closeCourseDetail()
  else if (categoryDialogOpen.value) closeCategoryDialog()
}

onMounted(async () => {
  const routeMaster = Number(route.query.majorMasterId)
  const routeCategory = Number(route.query.courseCategoryId)
  masterId.value = routeMaster > 0 ? routeMaster : null
  categoryId.value = routeCategory > 0 ? routeCategory : null

  await loadMasters()
  if (masterId.value && !masters.value.some((item) => item.majorMasterId === masterId.value)) {
    masterId.value = null
    categoryId.value = null
    await updateUrl()
  }

  if (masterId.value) {
    await loadCategories()
    if (categoryId.value) await loadCourses()
  }

  window.addEventListener('keydown', handleKeydown)
})

onBeforeUnmount(() => {
  if (searchTimer) clearTimeout(searchTimer)
  window.removeEventListener('keydown', handleKeydown)
})
</script>

<template>
  <section class="min-w-0 text-base text-slate-900">
    <header class="mb-6 flex flex-wrap items-end justify-between gap-4">
      <div>
        <p class="mb-1 text-base font-semibold text-blue-700">การจัดการรายวิชา</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight">รายวิชา</h1>
        <p class="mt-1.5 text-base text-slate-500">เลือกวิชาเอก / สาขา → ประเภทรายวิชา → รายวิชา</p>
      </div>
      <ReportPdfActions
        v-if="selectedCategory"
        :loading="pdfLoading"
        @preview="previewCoursePdf"
        @print="printCoursePdf"
        @download="downloadCoursePdf"
      />
    </header>

    <p v-if="pdfError" class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-base text-red-700">
      {{ pdfError }}
    </p>

    <CourseStepNavigation
      :step="currentStep"
      :master-name="master?.nameTh"
      :category-name="selectedCategory?.nameTh"
      @go-major="resetToMasters"
      @go-category="resetToCategories"
    />

    <nav v-if="master" class="flex flex-wrap items-center gap-2 text-base text-slate-500" aria-label="ตำแหน่งปัจจุบัน">
      <button class="font-medium text-blue-700 hover:underline" type="button" @click="resetToMasters">รายวิชา</button>
      <span>/</span>
      <button class="font-medium text-blue-700 hover:underline" type="button" @click="resetToCategories">{{ master.nameTh }}</button>
      <template v-if="selectedCategory">
        <span>/</span>
        <span class="font-semibold text-slate-700">{{ selectedCategory.nameTh }}</span>
      </template>
    </nav>

    <CourseMajorStep
      v-if="!master"
      :items="filteredMasters"
      :loading="loadingMasters"
      :search="masterSearch"
      :can-manage="canManage"
      @update:search="masterSearch = $event"
      @select="chooseMaster"
    />

    <CourseCategoryStep
      v-else-if="!selectedCategory"
      :master="master"
      :items="categories"
      :loading="loadingCategories"
      :can-manage="canManage"
      @select="chooseCategory"
      @create="openCategory()"
      @edit="openCategory"
      @delete="deletingCategory = $event"
      @reorder="reorderCategory"
    />

    <CourseListStep
      v-else
      :master="master"
      :category="selectedCategory"
      :items="courses"
      :loading="loadingCourses"
      :can-manage="canManage"
      :search="search"
      :status="status"
      @update:search="search = $event"
      @update:status="setCourseStatus"
      @create="openCourse()"
      @detail="showCourseDetail"
      @edit="openCourse"
      @delete="deletingCourse = $event"
    />

    <CourseCategoryDialog
      :open="categoryDialogOpen"
      :master="master"
      :editing="editingCategory"
      :saving="savingCategory"
      @close="closeCategoryDialog"
      @save="saveCategory"
    />

    <CourseDetailDialog
      :open="courseDetailOpen"
      :course="selectedCourseDetail"
      :can-manage="canManage"
      @close="closeCourseDetail"
      @edit="editCourseFromDetail"
    />

    <DeleteConfirmDialog
      :open="Boolean(deletingCategory)"
      title="ลบประเภทรายวิชา"
      :message="deletingCategory ? `ต้องการลบ ${deletingCategory.nameTh} หรือไม่?` : ''"
      warning="หากมีรายวิชาอยู่ในประเภทนี้ ระบบจะไม่อนุญาตให้ลบ"
      :busy="deleting"
      @close="closeCategoryDelete"
      @confirm="deleteCategory"
    />

    <DeleteConfirmDialog
      :open="Boolean(deletingCourse)"
      title="ลบรายวิชา"
      :message="deletingCourse ? `ต้องการลบ ${deletingCourse.courseCode || ''} ${deletingCourse.courseNameTh} หรือไม่?` : ''"
      warning="รายวิชาที่ถูกใช้งานในโครงสร้างหลักสูตรจะไม่สามารถลบได้"
      :busy="deleting"
      @close="closeCourseDelete"
      @confirm="deleteCourse"
    />
  </section>
</template>
