<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'

import { courseService } from '@/services/courseService'
import { majorMasterService } from '@/services/majorMasterService'
import { courseCategoryService } from '@/services/courseCategoryService'
import { useAppAlert } from '@/composables/useAppAlert'
import { getApiErrorMessage } from '@/utils/apiError'

import type { CreateCourseRequest } from '@/models/course'
import {
  COURSE_TYPE_OPTIONS,
  DEFAULT_COURSE_HOURS,
  defaultCredit,
  internshipHoursFields,
  totalCourseHours,
} from '@/utils/courseDisplay'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'

// Short courses are managed from their own page, so this form offers normal and internship only.
const courseTypeOptions = COURSE_TYPE_OPTIONS.filter((option) => option.value !== 1)

const route = useRoute()
const router = useRouter()
const alert = useAppAlert()

const courseId = Number(route.params.courseId) || null

const saving = ref(false)
const loading = ref(false)

const majorMasters = ref<MajorMaster[]>([])
const categories = ref<CourseCategory[]>([])

const selectedMajorMasterId = ref(
  Number(route.query.majorMasterId) || 0,
)

const contextMajorMasterId =
  Number(route.query.majorMasterId) || 0

const contextCategoryId =
  Number(route.query.courseCategoryId) || 0

const form = reactive<CreateCourseRequest>({
  courseCategoryId: 0,
  courseCode: null,
  courseNameTh: '',
  courseNameEn: null,
  courseYear: null,
  credit: defaultCredit(0),
  ...DEFAULT_COURSE_HOURS,
  descriptionTh: null,
  descriptionEn: null,
  status: 'ACTIVE',
  courseType: 0,
})

// Internships record only credit and internship hours.
const isInternship = computed(() => form.courseType === 2)
const internshipHours = ref(0)

// On a new course, switching type swaps in that type's default credit (3 normal / 6 internship).
watch(
  () => form.courseType,
  (courseType, previousType) => {
    if (!courseId && form.credit === defaultCredit(previousType)) {
      form.credit = defaultCredit(courseType)
    }
  },
)

const selectedMaster = computed(
  () =>
    majorMasters.value.find(
      (item) =>
        item.majorMasterId === selectedMajorMasterId.value,
    ) ?? null,
)

const selectedCategory = computed(
  () =>
    categories.value.find(
      (item) =>
        item.courseCategoryId === form.courseCategoryId,
    ) ?? null,
)

const contextLocked = computed(
  () =>
    !courseId &&
    contextMajorMasterId > 0 &&
    contextCategoryId > 0,
)

const inputClass =
  'min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-base font-normal text-slate-900 shadow-sm outline-none transition placeholder:text-slate-400 hover:border-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500'

const selectClass =
  'min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2.5 text-base font-normal text-slate-900 shadow-sm outline-none transition hover:border-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500'

const textareaClass =
  'min-h-[140px] w-full resize-y rounded-xl border border-slate-300 bg-white px-3.5 py-3 text-base font-normal leading-7 text-slate-900 shadow-sm outline-none transition placeholder:text-slate-400 hover:border-slate-400 focus:border-blue-500 focus:ring-4 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500'

const backToCourses = async () => {
  await router.push({
    path: '/courses',
    query: {
      majorMasterId:
        selectedMajorMasterId.value ||
        contextMajorMasterId ||
        undefined,

      courseCategoryId:
        form.courseCategoryId ||
        contextCategoryId ||
        undefined,
    },
  })
}

const loadCategories = async (
  majorMasterId: number,
  keepCategory = false,
) => {
  categories.value = majorMasterId
    ? (
        await courseCategoryService.getAll({
          majorMasterId,
          pageIndex: 1,
          pageSize: 500,
          status: 'ACTIVE',
        })
      ).data.data
    : []

  if (
    !keepCategory &&
    !categories.value.some(
      (item) =>
        item.courseCategoryId === form.courseCategoryId,
    )
  ) {
    form.courseCategoryId = 0
  }
}

const changeMajor = async () => {
  form.courseCategoryId = 0

  await loadCategories(
    selectedMajorMasterId.value,
  )
}

const load = async () => {
  loading.value = true

  try {
    majorMasters.value = (
      await majorMasterService.getAll({
        pageIndex: 1,
        pageSize: 500,
        status: 'ACTIVE',
      })
    ).data.data

    if (!courseId) {
      if (selectedMajorMasterId.value) {
        await loadCategories(
          selectedMajorMasterId.value,
          true,
        )
      }

      if (
        contextCategoryId &&
        categories.value.some(
          (item) =>
            item.courseCategoryId ===
            contextCategoryId,
        )
      ) {
        form.courseCategoryId =
          contextCategoryId
      }

      return
    }

    const { data } =
      await courseService.getById(courseId)

    if (data.courseType === 1) {
      alert.error(
        'รายการนี้เป็นหลักสูตรระยะสั้น กรุณาจัดการจากหน้าหลักสูตรระยะสั้น',
      )

      await router.push(
        '/short-course-transfers',
      )

      return
    }

    Object.assign(form, {
      courseCategoryId:
        data.courseCategoryId,

      courseCode:
        data.courseCode,

      courseNameTh:
        data.courseNameTh,

      courseNameEn:
        data.courseNameEn,

      courseYear:
        data.courseYear,

      credit:
        data.credit,

      lectureHours:
        data.lectureHours,

      practiceHours:
        data.practiceHours,

      selfStudyHours:
        data.selfStudyHours,

      descriptionTh:
        data.descriptionTh,

      descriptionEn:
        data.descriptionEn,

      status:
        data.status,

      courseType:
        data.courseType,
    })

    internshipHours.value =
      totalCourseHours(data)

    selectedMajorMasterId.value =
      data.majorMasterId

    await loadCategories(
      data.majorMasterId,
      true,
    )
  } catch {
    alert.error(
      'ไม่สามารถโหลดข้อมูลรายวิชาได้',
    )
  } finally {
    loading.value = false
  }
}

const save = async () => {
  const code =
    form.courseCode?.trim() || null

  if (
    !form.courseNameTh.trim() ||
    !code
  ) {
    alert.error(
      'กรุณากรอกชื่อภาษาไทยและรหัสรายวิชา',
    )
    return
  }

  if (!selectedMajorMasterId.value) {
    alert.error(
      'กรุณาเลือกวิชาเอก / สาขา',
    )
    return
  }

  if (!form.courseCategoryId) {
    alert.error(
      'กรุณาเลือกประเภทรายวิชา',
    )
    return
  }

  if (
    form.courseYear !== null &&
    (
      !Number.isInteger(form.courseYear) ||
      form.courseYear < 2400 ||
      form.courseYear > 2700
    )
  ) {
    alert.error(
      'ปีรายวิชาต้องอยู่ระหว่าง 2400-2700',
    )
    return
  }

  if (
    isInternship.value &&
    (
      !Number.isFinite(internshipHours.value) ||
      internshipHours.value < 0
    )
  ) {
    alert.error(
      'จำนวนชั่วโมงฝึกงานต้องเป็นศูนย์หรือมากกว่า',
    )
    return
  }

  saving.value = true

  try {
    const payload: CreateCourseRequest = {
      ...form,

      ...(isInternship.value
        ? internshipHoursFields(internshipHours.value)
        : {}),

      courseCode:
        code,

      courseNameTh:
        form.courseNameTh.trim(),

      courseNameEn:
        form.courseNameEn?.trim() ||
        null,

      descriptionTh:
        form.descriptionTh?.trim() ||
        null,

      descriptionEn:
        form.descriptionEn?.trim() ||
        null,
    }

    if (courseId) {
      await courseService.update(
        courseId,
        payload,
      )
    } else {
      await courseService.create(
        payload,
      )
    }

    alert.success(
      courseId
        ? 'แก้ไขรายวิชาสำเร็จ'
        : 'เพิ่มรายวิชาสำเร็จ',
    )

    await backToCourses()
  } catch (error) {
    alert.error(
      getApiErrorMessage(
        error,
        'บันทึกข้อมูลรายวิชาไม่สำเร็จ',
      ),
    )
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <section
    class="grid w-full min-w-0 max-w-none
           gap-5 text-slate-900"
  >
    <!-- Header -->
    <header
      class="flex flex-col gap-4 border-b
             border-slate-200 pb-5
             lg:flex-row lg:items-end
             lg:justify-between"
    >
      <div class="min-w-0">
        <p
          class="mb-1 text-base font-semibold
                 text-blue-700"
        >
          การจัดการรายวิชา
        </p>

        <h1
          class="m-0 text-2xl font-bold
                 tracking-tight text-slate-950"
        >
          {{
            courseId
              ? 'แก้ไขรายวิชา'
              : 'เพิ่มรายวิชา'
          }}
        </h1>

        <p
          class="mt-1.5 text-base leading-6
                 text-slate-500"
        >
          กรอกข้อมูลรายวิชาปกติ
          โดยรายวิชาจะอยู่ภายใต้สาขาและประเภทที่เลือก
        </p>
      </div>

      <button
        type="button"
        class="inline-flex min-h-11 shrink-0
               items-center justify-center
               rounded-xl border border-blue-200
               bg-blue-50 px-4 text-base
               font-semibold text-blue-700
               transition hover:border-blue-300
               hover:bg-blue-100"
        @click="backToCourses"
      >
        กลับไปรายการรายวิชา
      </button>
    </header>

    <!-- Loading -->
    <div
      v-if="loading"
      class="rounded-2xl border
             border-slate-200 bg-white
             px-6 py-16 text-center
             text-base text-slate-500
             shadow-sm"
    >
      กำลังโหลดข้อมูล...
    </div>

    <!-- Form -->
    <form
      v-else
      class="grid gap-5"
      @submit.prevent="save"
    >
      <!-- Context -->
      <section
        class="rounded-2xl border
               border-blue-200 bg-blue-50/60
               p-5 shadow-sm"
      >
        <div
          class="flex flex-col gap-3
                 sm:flex-row sm:items-start
                 sm:justify-between"
        >
          <div>
            <h2
              class="m-0 text-lg font-bold
                     text-slate-900"
            >
              บริบทของรายวิชา
            </h2>

            <p
              class="mt-1 text-base
                     text-slate-600"
            >
              กำหนดว่าวิชานี้เป็นของสาขาและประเภทรายวิชาใด
            </p>
          </div>

          <span
            v-if="contextLocked"
            class="inline-flex w-fit
                   items-center rounded-full
                   border border-blue-200
                   bg-white px-3 py-1.5
                   text-base font-semibold
                   text-blue-700"
          >
            กำหนดจากหน้ารายวิชาแล้ว
          </span>
        </div>

        <!-- Locked -->
        <div
          v-if="contextLocked"
          class="mt-5 grid gap-4
                 md:grid-cols-2"
        >
          <div
            class="rounded-xl border
                   border-slate-200 bg-white
                   p-4 shadow-sm"
          >
            <span
              class="text-base font-semibold
                     text-slate-500"
            >
              วิชาเอก / สาขา
            </span>

            <strong
              class="mt-1.5 block
                     text-base font-semibold
                     text-slate-900"
            >
              {{
                selectedMaster?.nameTh ||
                '-'
              }}
            </strong>

          </div>

          <div
            class="rounded-xl border
                   border-slate-200 bg-white
                   p-4 shadow-sm"
          >
            <span
              class="text-base font-semibold
                     text-slate-500"
            >
              ประเภทรายวิชา
            </span>

            <strong
              class="mt-1.5 block
                     text-base font-semibold
                     text-slate-900"
            >
              {{
                selectedCategory?.nameTh ||
                '-'
              }}
            </strong>
          </div>
        </div>

        <!-- Editable -->
        <div
          v-else
          class="mt-5 grid gap-4
                 md:grid-cols-2"
        >
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              วิชาเอก / สาขา
              <span class="text-red-600">
                *
              </span>
            </span>

            <select
              v-model.number="
                selectedMajorMasterId
              "
              :class="selectClass"
              required
              @change="changeMajor"
            >
              <option :value="0">
                -- เลือกวิชาเอก / สาขา --
              </option>

              <option
                v-for="major in majorMasters"
                :key="major.majorMasterId"
                :value="major.majorMasterId"
              >
                {{ major.nameTh }}
              </option>
            </select>
          </label>

          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ประเภทรายวิชา
              <span class="text-red-600">
                *
              </span>
            </span>

            <select
              v-model.number="
                form.courseCategoryId
              "
              :class="selectClass"
              required
              :disabled="
                !selectedMajorMasterId
              "
            >
              <option :value="0">
                -- เลือกประเภทรายวิชา --
              </option>

              <option
                v-for="category in categories"
                :key="
                  category.courseCategoryId
                "
                :value="
                  category.courseCategoryId
                "
              >
                {{ category.nameTh }}
              </option>
            </select>
          </label>
        </div>
      </section>

      <!-- Basic Information -->
      <section
        class="rounded-2xl border
               border-slate-200 bg-white
               p-5 shadow-sm sm:p-6"
      >
        <div
          class="mb-5 border-b
                 border-slate-200 pb-4"
        >
          <h2
            class="m-0 text-lg font-bold
                   text-slate-900"
          >
            ข้อมูลพื้นฐาน
          </h2>

          <p
            class="mt-1 text-base
                   text-slate-500"
          >
            รหัส ชื่อ ปี และสถานะของรายวิชา
          </p>
        </div>

        <div
          class="grid gap-x-5 gap-y-4
                 md:grid-cols-2"
        >
          <!-- Course Code -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              รหัสรายวิชา
              <span class="text-red-600">
                *
              </span>
            </span>

            <input
              v-model="form.courseCode"
              :class="inputClass"
              required
              placeholder="เช่น 41223040"
            />
          </label>

          <!-- Year -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ปีรายวิชา
            </span>

            <input
              v-model.number="
                form.courseYear
              "
              :class="inputClass"
              min="2400"
              max="2700"
              placeholder="เช่น 2569"
              type="number"
            />
          </label>

          <!-- Thai -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ชื่อภาษาไทย
              <span class="text-red-600">
                *
              </span>
            </span>

            <input
              v-model="
                form.courseNameTh
              "
              :class="inputClass"
              required
              placeholder="กรอกชื่อรายวิชาภาษาไทย"
            />
          </label>

          <!-- English -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ชื่อภาษาอังกฤษ
            </span>

            <input
              v-model="
                form.courseNameEn
              "
              :class="inputClass"
              placeholder="กรอกชื่อรายวิชาภาษาอังกฤษ"
            />
          </label>

          <!-- Status -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700
                   md:max-w-md"
          >
            <span>
              สถานะ
            </span>

            <select
              v-model="form.status"
              :class="selectClass"
            >
              <option value="ACTIVE">
                ใช้งาน
              </option>

              <option value="INACTIVE">
                ไม่ใช้งาน
              </option>
            </select>
          </label>

          <!-- Course Type -->
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700
                   md:max-w-md"
          >
            <span>
              ประเภทวิชา
            </span>

            <select
              v-model.number="form.courseType"
              :class="selectClass"
            >
              <option
                v-for="option in courseTypeOptions"
                :key="option.value"
                :value="option.value"
              >
                {{ option.label }}
              </option>
            </select>
          </label>
        </div>
      </section>

      <!-- Credit -->
      <section
        class="rounded-2xl border
               border-slate-200 bg-white
               p-5 shadow-sm sm:p-6"
      >
        <div
          class="mb-5 border-b
                 border-slate-200 pb-4"
        >
          <h2
            class="m-0 text-lg font-bold
                   text-slate-900"
          >
            {{
              isInternship
                ? 'หน่วยกิตและชั่วโมงฝึกงาน'
                : 'หน่วยกิตและชั่วโมงเรียน'
            }}
          </h2>

          <p
            class="mt-1 text-base
                   text-slate-500"
          >
            กำหนดจำนวนหน่วยกิตและชั่วโมงตามรูปแบบรายวิชา
          </p>
        </div>

        <div
          class="grid gap-4
                 sm:grid-cols-2
                 xl:grid-cols-4"
        >
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              หน่วยกิต
            </span>

            <input
              v-model.number="
                form.credit
              "
              :class="inputClass"
              min="0"
              type="number"
              required
            />
          </label>

          <label
            v-if="isInternship"
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              จำนวนชั่วโมงฝึกงาน
            </span>

            <input
              v-model.number="internshipHours"
              :class="inputClass"
              min="0"
              type="number"
              required
            />
          </label>

          <template v-else>
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ทฤษฎี
            </span>

            <input
              v-model.number="
                form.lectureHours
              "
              :class="inputClass"
              min="0"
              type="number"
              required
            />
          </label>

          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ปฏิบัติ
            </span>

            <input
              v-model.number="
                form.practiceHours
              "
              :class="inputClass"
              min="0"
              type="number"
              required
            />
          </label>

          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              ศึกษาด้วยตนเอง
            </span>

            <input
              v-model.number="
                form.selfStudyHours
              "
              :class="inputClass"
              min="0"
              type="number"
              required
            />
          </label>
          </template>
        </div>
      </section>

      <!-- Description -->
      <section
        class="rounded-2xl border
               border-slate-200 bg-white
               p-5 shadow-sm sm:p-6"
      >
        <div
          class="mb-5 border-b
                 border-slate-200 pb-4"
        >
          <h2
            class="m-0 text-lg font-bold
                   text-slate-900"
          >
            คำอธิบายรายวิชา
          </h2>

          <p
            class="mt-1 text-base
                   text-slate-500"
          >
            รายละเอียดเนื้อหารายวิชา สามารถเว้นว่างได้
          </p>
        </div>

        <div class="grid gap-5">
          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              คำอธิบายภาษาไทย
            </span>

            <textarea
              v-model="
                form.descriptionTh
              "
              :class="textareaClass"
              rows="5"
              placeholder="กรอกรายละเอียดและคำอธิบายรายวิชาภาษาไทย"
            />
          </label>

          <label
            class="grid gap-2 text-base
                   font-semibold text-slate-700"
          >
            <span>
              คำอธิบายภาษาอังกฤษ
            </span>

            <textarea
              v-model="
                form.descriptionEn
              "
              :class="textareaClass"
              rows="5"
              placeholder="กรอกรายละเอียดและคำอธิบายรายวิชาภาษาอังกฤษ"
            />
          </label>
        </div>
      </section>

      <!-- Footer -->
      <footer
        class="sticky bottom-4 z-20
               flex flex-wrap items-center
               justify-end gap-3
               rounded-2xl border
               border-slate-200 bg-white/95
               p-4 shadow-lg backdrop-blur"
      >
        <button
          type="button"
          :disabled="saving"
          class="inline-flex min-h-11
                 items-center justify-center
                 rounded-xl border
                 border-slate-300 bg-white
                 px-5 text-base font-semibold
                 text-slate-700 transition
                 hover:bg-slate-50
                 disabled:cursor-not-allowed
                 disabled:bg-slate-100
                 disabled:text-slate-400"
          @click="backToCourses"
        >
          ยกเลิก
        </button>

        <button
          type="submit"
          :disabled="saving"
          class="inline-flex min-h-11
                 min-w-40 items-center
                 justify-center rounded-xl
                 bg-blue-600 px-5
                 text-base font-semibold
                 text-white shadow-sm
                 transition hover:bg-blue-700
                 focus-visible:outline-none
                 focus-visible:ring-4
                 focus-visible:ring-blue-200
                 disabled:cursor-not-allowed
                 disabled:bg-slate-300
                 disabled:text-slate-500"
        >
          {{
            saving
              ? 'กำลังบันทึก...'
              : courseId
                ? 'บันทึกการแก้ไข'
                : 'บันทึกรายวิชา'
          }}
        </button>
      </footer>
    </form>
  </section>
</template>