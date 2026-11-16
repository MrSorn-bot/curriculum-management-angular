<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue'
import axios from 'axios'
import { courseService } from '@/services/courseService'
import { majorMasterService } from '@/services/majorMasterService'
import { courseCategoryService } from '@/services/courseCategoryService'
import { isPlaceholderShortCourseCode, shortCourseReference } from '@/utils/courseDisplay'
import type { CreateCourseRequest, UpdateCourseRequest } from '@/models/course'
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'

const props = defineProps<{
  open: boolean
  courseId: number | null
}>()

const emit = defineEmits<{
  close: []
  saved: []
}>()

const loading = ref(false)
const saving = ref(false)
const error = ref('')
const majorMasters = ref<MajorMaster[]>([])
const categories = ref<CourseCategory[]>([])
const selectedMajorMasterId = ref(0)
const currentBuddhistYear = new Date().getFullYear() + 543
const form = reactive<CreateCourseRequest>({
  courseCategoryId: 0,
  courseCode: null,
  courseNameTh: '',
  courseNameEn: null,
  courseYear: currentBuddhistYear,
  credit: 0,
  lectureHours: 0,
  practiceHours: 0,
  selfStudyHours: 0,
  descriptionTh: null,
  descriptionEn: null,
  status: 'ACTIVE',
  courseType: 1,
})

const isEditing = computed(() => props.courseId !== null)
const courseReference = computed(() => props.courseId
  ? shortCourseReference(props.courseId, form.courseCode)
  : '')

const apiError = (reason: unknown, fallback: string) =>
  axios.isAxiosError(reason) && typeof reason.response?.data?.message === 'string'
    ? reason.response.data.message
    : fallback

const resetForm = () => {
  selectedMajorMasterId.value = 0
  categories.value = []
  Object.assign(form, {
    courseCategoryId: 0,
    courseCode: null,
    courseNameTh: '',
    courseNameEn: null,
    courseYear: currentBuddhistYear,
    credit: 0,
    lectureHours: 0,
    practiceHours: 0,
    selfStudyHours: 0,
    descriptionTh: null,
    descriptionEn: null,
    status: 'ACTIVE',
    courseType: 1,
  })
}

const loadMajors = async () => {
  majorMasters.value = (await majorMasterService.getAll({ pageIndex: 1, pageSize: 500 })).data.data
}
const loadCategories = async () => {
  categories.value = selectedMajorMasterId.value ? (await courseCategoryService.getAll({ majorMasterId: selectedMajorMasterId.value, pageIndex: 1, pageSize: 500 })).data.data : []
  if (!categories.value.some(x => x.courseCategoryId === form.courseCategoryId)) form.courseCategoryId = 0
}

const loadCourse = async () => {
  if (!props.courseId) return
  loading.value = true
  error.value = ''
  try {
    const { data } = await courseService.getById(props.courseId)
    if (data.courseType !== 1) {
      error.value = 'รายการที่เลือกไม่ใช่หลักสูตร/รายวิชาระยะสั้น'
      return
    }
    Object.assign(form, {
      courseCategoryId: data.courseCategoryId,
      
      courseCode: isPlaceholderShortCourseCode(data.courseCode) ? null : data.courseCode,
      courseNameTh: data.courseNameTh,
      courseNameEn: data.courseNameEn,
      courseYear: data.courseYear,
      credit: 0,
      lectureHours: data.lectureHours,
      practiceHours: data.practiceHours,
      selfStudyHours: data.selfStudyHours,
      descriptionTh: data.descriptionTh,
      descriptionEn: data.descriptionEn,
      status: data.status,
      courseType: 1,
    })
    selectedMajorMasterId.value = data.majorMasterId
    await loadCategories()
  } catch (reason) {
    error.value = apiError(reason, 'โหลดข้อมูลหลักสูตรระยะสั้นไม่สำเร็จ')
  } finally {
    loading.value = false
  }
}

watch(() => [props.open, props.courseId] as const, ([open, courseId]) => {
  if (!open) return
  loading.value = true
  error.value = ''
  void (async () => {
    try {
      await loadMajors()
      if (courseId) await loadCourse()
      else resetForm()
    } catch (reason) {
      error.value = apiError(reason, 'โหลดข้อมูลสำหรับแบบฟอร์มไม่สำเร็จ')
    } finally {
      loading.value = false
    }
  })()
})

const save = async () => {
  if (saving.value) return
  const courseCode = form.courseCode?.trim() || null
  if (!form.courseNameTh.trim()) {
    error.value = 'กรุณากรอกชื่อหลักสูตร/รายวิชาระยะสั้นภาษาไทย'
    return
  }
  if (!courseCode) {
    error.value = 'กรุณากรอกรหัสหลักสูตรระยะสั้น'
    return
  }
  if (!form.courseCategoryId) {
    error.value = 'กรุณาเลือกประเภทรายวิชา'
    return
  }
  if (isPlaceholderShortCourseCode(courseCode)) {
    error.value = 'ห้ามใช้เลข 0, 1 หรือ 2 เป็นเลขอ้างอิงชั่วคราว'
    return
  }
  if (form.courseYear === null || !Number.isInteger(form.courseYear) || form.courseYear < 2400 || form.courseYear > 2700) {
    error.value = 'กรุณากรอกปีหลักสูตรระหว่าง 2400-2700'
    return
  }
  const hours = [form.lectureHours, form.practiceHours, form.selfStudyHours]
  if (hours.some((value) => !Number.isFinite(value) || value < 0)) {
    error.value = 'จำนวนชั่วโมงต้องเป็นศูนย์หรือมากกว่า'
    return
  }

  saving.value = true
  error.value = ''
  try {
    const payload: CreateCourseRequest | UpdateCourseRequest = {
      courseCategoryId: form.courseCategoryId,
      courseCode,
      courseNameTh: form.courseNameTh.trim(),
      courseNameEn: form.courseNameEn?.trim() || null,
      courseYear: form.courseYear,
      credit: 0,
      lectureHours: form.lectureHours,
      practiceHours: form.practiceHours,
      selfStudyHours: form.selfStudyHours,
      descriptionTh: form.descriptionTh?.trim() || null,
      descriptionEn: form.descriptionEn?.trim() || null,
      status: form.status,
      courseType: 1,
    }
    if (props.courseId) await courseService.update(props.courseId, payload)
    else await courseService.create(payload)
    emit('saved')
    emit('close')
  } catch (reason) {
    error.value = apiError(reason, 'บันทึกข้อมูลหลักสูตรระยะสั้นไม่สำเร็จ')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div v-if="open" class="backdrop fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4" @click.self="emit('close')">
    <form class="modal max-h-[90vh] overflow-auto rounded-2xl border border-slate-200 bg-white shadow-2xl" @submit.prevent="save">
      <header>
        <div>
          <h2>{{ isEditing ? 'แก้ไขหลักสูตรระยะสั้น' : 'เพิ่มหลักสูตรระยะสั้น' }}</h2>
          <p v-if="courseReference">เลขอ้างอิงปัจจุบัน: {{ courseReference }}</p>
        </div>
        <button type="button" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-transparent px-4 text-base font-medium text-slate-600 transition hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-50" @click="emit('close')">ปิด</button>
      </header>

      <p v-if="error" class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-base text-red-700">{{ error }}</p>
      <p v-if="loading" class="text-base text-slate-500">กำลังโหลดข้อมูล...</p>
      <template v-else>
        <div class="grid">
          <label class="full">วิชาเอก / สาขา
            <select v-model.number="selectedMajorMasterId" @change="loadCategories">
              <option :value="0">-- เลือกสาขา --</option>
              <option v-for="master in majorMasters" :key="master.majorMasterId" :value="master.majorMasterId">{{ master.nameTh }}</option>
            </select>
          </label>
          <label class="full">ประเภทรายวิชา
            <select v-model.number="form.courseCategoryId" :disabled="!selectedMajorMasterId">
              <option :value="0">-- เลือกประเภทรายวิชา --</option>
              <option v-for="category in categories" :key="category.courseCategoryId" :value="category.courseCategoryId">
                {{ category.nameTh }}
              </option>
            </select>
          </label>
          <label class="full">ชื่อหลักสูตร/รายวิชาระยะสั้นภาษาไทย
            <input v-model="form.courseNameTh" required />
          </label>
          <label class="full">ชื่อภาษาอังกฤษ
            <input v-model="form.courseNameEn" />
          </label>
          <label>รหัสหลักสูตรระยะสั้น
            <input v-model="form.courseCode" required />
          </label>
          <label>ปีหลักสูตร
            <input v-model.number="form.courseYear" type="number" min="2400" max="2700" required />
          </label>
          <label>สถานะ
            <select v-model="form.status"><option value="ACTIVE">ใช้งาน</option><option value="INACTIVE">ไม่ใช้งาน</option></select>
          </label>
          <fieldset class="full hours">
            <legend>จำนวนชั่วโมง</legend>
            <label>ทฤษฎี
              <input v-model.number="form.lectureHours" type="number" min="0" required />
            </label>
            <label>ปฏิบัติ
              <input v-model.number="form.practiceHours" type="number" min="0" required />
            </label>
            <label>ศึกษาด้วยตนเอง
              <input v-model.number="form.selfStudyHours" type="number" min="0" required />
            </label>
          </fieldset>
          <label class="full">คำอธิบายภาษาไทย
            <textarea v-model="form.descriptionTh" rows="4" />
          </label>
          <label class="full">คำอธิบายภาษาอังกฤษ
            <textarea v-model="form.descriptionEn" rows="4" />
          </label>
        </div>
        <footer>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('close')">ยกเลิก</button>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" :disabled="saving">
            {{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}
          </button>
        </footer>
      </template>
    </form>
  </div>
</template>

<style scoped>
.backdrop{position:fixed;z-index:60;inset:0;display:grid;place-items:center;padding:20px;background:#0f172a88}.modal{width:min(800px,96vw);max-height:92vh;overflow:auto;padding:24px;border-radius:14px;background:#fff}.modal header,footer{display:flex;justify-content:space-between;align-items:center;gap:12px}.modal h2,.modal p{margin:0}.modal header p,.muted{margin-top:4px;color:#64748b}.grid{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin:18px 0}.grid label{display:grid;gap:6px;font-weight:600}.full{grid-column:span 2}.hours{display:grid;grid-template-columns:repeat(3,1fr);gap:14px;margin:0;padding:12px 14px 14px;border:1px solid #e2e8f0;border-radius:10px}.hours legend{padding:0 6px;font-weight:700}.hours label{display:grid;gap:6px;font-weight:600}input,select,textarea{width:100%;box-sizing:border-box;padding:9px;border:1px solid #cbd5e1;border-radius:8px;font:inherit}button{padding:8px 12px;border:0;border-radius:8px;cursor:pointer}button:disabled{opacity:.5;cursor:not-allowed}.primary{background:#2563eb;color:#fff}.ghost{background:transparent}.error{margin-top:14px!important;padding:10px;border-radius:8px;background:#fef2f2;color:#dc2626;white-space:pre-line}@media(max-width:640px){.grid,.hours{grid-template-columns:1fr}.full{grid-column:auto}.modal{padding:16px}}
</style>
