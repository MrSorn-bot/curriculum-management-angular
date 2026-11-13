<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import { curriculumService } from '@/services/curriculumService'
import { majorService } from '@/services/majorService'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { useAppAlert } from '@/composables/useAppAlert'
import { useAppConfirm } from '@/composables/useAppConfirm'
import { useAutoFilter } from '@/composables/useAutoFilter'
import { useAuthStore } from '@/stores/auth'
import { useReportPdf } from '@/composables/useReportPdf'
import ReportPdfActions from '@/components/ReportPdfActions.vue'
import DocumentViewerModal, { type DocumentItem } from '@/components/DocumentViewerModal.vue'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import { FileText } from 'lucide-vue-next'

import { DEGREE_LEVELS, degreeLevelLabel } from '@/constants/appConstants'

import type {
  Curriculum,
  CreateCurriculumRequest,
  UpdateCurriculumRequest,
  DegreeLevel,
} from '@/models/curriculum'

const curriculums = ref<Curriculum[]>([])

const authStore = useAuthStore()

const canManage = computed(() => authStore.isStaff)

const router = useRouter()

const loading = ref(false)

const errorMessage = ref('')

const { openPdf, pdfLoading, pdfError } = useReportPdf()

const docModalOpen = ref(false)
const docModalTitle = ref('')
const docModalFiles = ref<DocumentItem[]>([])
const docLoading = ref(false)

const openCurriculumDocuments = async (curriculum: Curriculum) => {
  docLoading.value = true
  try {
    const [majorsRes, oldTransfersRes, newTransfersRes] = await Promise.all([
      majorService.getAll({ curriculumId: curriculum.curriculumId, pageSize: 100 }),
      curriculumTransferService.getAll({ oldCurriculumId: curriculum.curriculumId, pageSize: 50 }).catch(() => ({ data: { data: [] } })),
      curriculumTransferService.getAll({ newCurriculumId: curriculum.curriculumId, pageSize: 50 }).catch(() => ({ data: { data: [] } })),
    ])

    const docs: DocumentItem[] = splitStoredFilePaths(curriculum.tqf2FilePaths).map((p) => ({
      filePath: p,
      fileName: storedFileName(p),
      category: 'tqf2',
      categoryLabel: 'มคอ.2',
      title: `มคอ.2 - หลักสูตร ${curriculum.curriculumNameTh}`,
    }))

    for (const major of majorsRes.data.data) {
      const career = splitStoredFilePaths(major.careerFilePaths)

      career.forEach((p) => {
        docs.push({
          filePath: p,
          fileName: storedFileName(p),
          category: 'career',
          categoryLabel: 'แนวทางอาชีพ',
          title: `แนวทางอาชีพ - สาขา ${major.majorNameTh}`,
        })
      })
    }

    const transferMap = new Map<number, any>()
    for (const t of [...(oldTransfersRes.data?.data || []), ...(newTransfersRes.data?.data || [])]) {
      transferMap.set(t.curriculumTransferId, t)
    }

    for (const transfer of transferMap.values()) {
      const comparisons = splitStoredFilePaths(transfer.comparisonFilePaths)
      comparisons.forEach((p) => {
        docs.push({
          filePath: p,
          fileName: storedFileName(p),
          category: 'comparison',
          categoryLabel: 'เทียบหลักสูตร',
          title: `เทียบหลักสูตร: ${transfer.oldCurriculumCode} -> ${transfer.newCurriculumCode}`,
        })
      })
    }

    if (!docs.length) {
      alert.info(`หลักสูตร “${curriculum.curriculumNameTh}” ยังไม่มีเอกสารแนบ (มคอ.2, แนวทางอาชีพ หรือเทียบหลักสูตร)`)
      return
    }

    docModalTitle.value = `เอกสารแนบของหลักสูตร: ${curriculum.curriculumNameTh} (${curriculum.curriculumCode})`
    docModalFiles.value = docs
    docModalOpen.value = true
  } catch {
    alert.error('ไม่สามารถโหลดเอกสารของหลักสูตรได้')
  } finally {
    docLoading.value = false
  }
}

const alert = useAppAlert()
const { confirm } = useAppConfirm()

watch(errorMessage, (message) => {
  if (message) alert.error(message)
})

const isFormOpen = ref(false)

const editingId = ref<number | null>(null)

const tqf2File = ref<File | null>(null)
const existingTqf2Files = ref<string[]>([])
const tqf2InputKey = ref(0)

const selectTqf2File = (event: Event) => {
  const file = (event.target as HTMLInputElement).files?.[0] ?? null
  tqf2File.value =
    file && (file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf'))
      ? file
      : null
}

const previewTqf2File = (filePath: string) => {
  docModalTitle.value = 'เอกสาร มคอ.2'
  docModalFiles.value = [
    {
      filePath,
      fileName: storedFileName(filePath),
      category: 'tqf2',
      categoryLabel: 'มคอ.2',
      title: storedFileName(filePath),
    },
  ]
  docModalOpen.value = true
}

const removeTqf2File = async (filePath: string) => {
  if (!editingId.value) return
  if (!(await confirm(`ต้องการลบไฟล์ “${storedFileName(filePath)}” หรือไม่?`))) return

  try {
    const response = await curriculumService.deleteTqf2File(editingId.value, filePath)
    existingTqf2Files.value = splitStoredFilePaths(response.data.tqf2FilePaths)
    alert.success('ลบไฟล์สำเร็จ')
    await loadCurriculums()
  } catch {
    alert.error('ลบไฟล์ไม่สำเร็จ')
  }
}

const search = ref('')

const degreeLevel = ref<DegreeLevel | null>(null)

/**
 * ปีปัจจุบันแบบ พ.ศ.
 *
 * เช่น
 * ค.ศ. 2026 + 543 = พ.ศ. 2569
 */
const CURRENT_YEAR = new Date().getFullYear() + 543

const formatCouncilApprovalDate = (value: string | null) =>
  value
    ? new Intl.DateTimeFormat('th-TH', { dateStyle: 'long' }).format(new Date(`${value}T00:00:00`))
    : '-'

/**
 * ประเภทชื่อปริญญา
 */
type DegreeType = 'SCIENCE' | 'EDUCATION' | 'CUSTOM'

const degreeType = ref<DegreeType>('SCIENCE')

/**
 * ข้อมูลชื่อปริญญาตามระดับ
 */
const DEFAULT_DEGREES: Record<
  DegreeLevel,
  {
    science: {
      nameTh: string
      nameEn: string
      abbrTh: string
      abbrEn: string
    }
    education: {
      nameTh: string
      nameEn: string
      abbrTh: string
      abbrEn: string
    }
  }
> = {
  BACHELOR: {
    science: {
      nameTh: 'วิทยาศาสตรบัณฑิต',
      nameEn: 'Bachelor of Science',
      abbrTh: 'วท.บ.',
      abbrEn: 'B.Sc.',
    },

    education: {
      nameTh: 'ครุศาสตรบัณฑิต',
      nameEn: 'Bachelor of Education',
      abbrTh: 'ค.บ.',
      abbrEn: 'B.Ed.',
    },
  },

  MASTER: {
    science: {
      nameTh: 'วิทยาศาสตรมหาบัณฑิต',
      nameEn: 'Master of Science',
      abbrTh: 'วท.ม.',
      abbrEn: 'M.Sc.',
    },

    education: {
      nameTh: 'ครุศาสตรมหาบัณฑิต',
      nameEn: 'Master of Education',
      abbrTh: 'ค.ม.',
      abbrEn: 'M.Ed.',
    },
  },

  DOCTORATE: {
    science: {
      nameTh: 'ปรัชญาดุษฎีบัณฑิต',
      nameEn: 'Doctor of Philosophy',
      abbrTh: 'ปร.ด.',
      abbrEn: 'Ph.D.',
    },

    education: {
      nameTh: 'ครุศาสตรดุษฎีบัณฑิต',
      nameEn: 'Doctor of Education',
      abbrTh: 'ค.ด.',
      abbrEn: 'Ed.D.',
    },
  },
}

const DEFAULT_DEGREE = DEFAULT_DEGREES.BACHELOR.science

const form = reactive<CreateCurriculumRequest>({
  curriculumCode: '',

  curriculumNameTh: '',

  curriculumNameEn: null,

  curriculumYear: CURRENT_YEAR,

  startAcademicYear: CURRENT_YEAR,

  councilApprovalDate: null,

  degreeLevel: 'BACHELOR',

  degreeNameTh: DEFAULT_DEGREE.nameTh,

  degreeNameEn: DEFAULT_DEGREE.nameEn,

  degreeAbbrTh: DEFAULT_DEGREE.abbrTh,

  degreeAbbrEn: DEFAULT_DEGREE.abbrEn,

  status: 'ACTIVE',

  description: null,
})

/**
 * เติมข้อมูลชื่อปริญญาตาม
 * ระดับ + ประเภทปริญญา
 */
const applyDegreeDefaults = () => {
  if (degreeType.value === 'CUSTOM') {
    return
  }

  const type =
    degreeType.value === 'SCIENCE'
      ? 'science'
      : 'education'

  const degree = DEFAULT_DEGREES[form.degreeLevel][type]

  form.degreeNameTh = degree.nameTh

  form.degreeNameEn = degree.nameEn

  form.degreeAbbrTh = degree.abbrTh

  form.degreeAbbrEn = degree.abbrEn
}

/**
 * ตรวจสอบว่าข้อมูลปริญญาที่มีอยู่
 * ตรงกับ preset ใด
 */
const detectDegreeType = () => {
  const levelDegrees = DEFAULT_DEGREES[form.degreeLevel]

  const science = levelDegrees.science

  const education = levelDegrees.education

  if (
    form.degreeNameTh === science.nameTh &&
    form.degreeNameEn === science.nameEn &&
    form.degreeAbbrTh === science.abbrTh &&
    form.degreeAbbrEn === science.abbrEn
  ) {
    degreeType.value = 'SCIENCE'
    return
  }

  if (
    form.degreeNameTh === education.nameTh &&
    form.degreeNameEn === education.nameEn &&
    form.degreeAbbrTh === education.abbrTh &&
    form.degreeAbbrEn === education.abbrEn
  ) {
    degreeType.value = 'EDUCATION'
    return
  }

  degreeType.value = 'CUSTOM'
}

/**
 * เมื่อเปลี่ยนระดับปริญญา
 */
const handleDegreeLevelChange = () => {
  if (degreeType.value !== 'CUSTOM') {
    applyDegreeDefaults()
  }
}

/**
 * เมื่อเปลี่ยนประเภทปริญญา
 */
const handleDegreeTypeChange = () => {
  if (degreeType.value !== 'CUSTOM') {
    applyDegreeDefaults()
  }
}

/**
 * reset form
 */
const resetForm = () => {
  editingId.value = null

  degreeType.value = 'SCIENCE'

  form.curriculumCode = ''

  form.curriculumNameTh = ''

  form.curriculumNameEn = null

  /**
   * ใช้ปีปัจจุบันแบบ พ.ศ.
   */
  form.curriculumYear = CURRENT_YEAR

  form.startAcademicYear = CURRENT_YEAR

  form.councilApprovalDate = null

  form.degreeLevel = 'BACHELOR'

  applyDegreeDefaults()

  form.status = 'ACTIVE'

  form.description = null

  tqf2File.value = null

  existingTqf2Files.value = []

  tqf2InputKey.value++
}

/**
 * โหลดข้อมูลหลักสูตร
 */
const loadCurriculums = async () => {
  loading.value = true

  errorMessage.value = ''

  try {
    const response = await curriculumService.getAll({
      search: search.value || null,

      degreeLevel: degreeLevel.value,

      pageIndex: 1,

      pageSize: 50,
    })

    curriculums.value = response.data.data
  } catch {
    errorMessage.value = 'โหลดข้อมูลหลักสูตรไม่สำเร็จ'
  } finally {
    loading.value = false
  }
}

/**
 * เปิดฟอร์มเพิ่ม
 */
const openCreateForm = () => {
  resetForm()

  isFormOpen.value = true
}

/**
 * parameter สำหรับ PDF
 */
const curriculumReportParams = () => ({
  search: search.value || null,

  degreeLevel: degreeLevel.value,
})

const previewPdf = () =>
  openPdf(
    'curriculums',
    curriculumReportParams(),
    'preview',
  )

const printPdf = () =>
  openPdf(
    'curriculums',
    curriculumReportParams(),
    'print',
  )

const exportPdf = () =>
  openPdf(
    'curriculums',
    curriculumReportParams(),
  )

/**
 * เปิดฟอร์มแก้ไข
 */
const openEditForm = (item: Curriculum) => {
  editingId.value = item.curriculumId

  form.curriculumCode = item.curriculumCode

  form.curriculumNameTh = item.curriculumNameTh

  form.curriculumNameEn = item.curriculumNameEn

  form.curriculumYear = item.curriculumYear

  form.startAcademicYear = item.startAcademicYear

  form.councilApprovalDate = item.councilApprovalDate

  form.degreeLevel = item.degreeLevel

  form.degreeNameTh = item.degreeNameTh

  form.degreeNameEn = item.degreeNameEn

  form.degreeAbbrTh = item.degreeAbbrTh

  form.degreeAbbrEn = item.degreeAbbrEn

  form.status = item.status

  form.description = item.description

  tqf2File.value = null

  existingTqf2Files.value = splitStoredFilePaths(item.tqf2FilePaths)

  tqf2InputKey.value++

  /**
   * ตรวจสอบว่าข้อมูลเดิมเป็น
   * วิทยาศาสตร์ / ครุศาสตร์ / กำหนดเอง
   */
  detectDegreeType()

  isFormOpen.value = true
}

/**
 * submit form
 */
const submitForm = async () => {
  let savedId: number

  try {
    if (editingId.value) {
      const payload: UpdateCurriculumRequest = {
        curriculumCode: form.curriculumCode,

        curriculumNameTh: form.curriculumNameTh,

        curriculumNameEn: form.curriculumNameEn,

        curriculumYear: form.curriculumYear,

        startAcademicYear: form.startAcademicYear,

        councilApprovalDate: form.councilApprovalDate,

        degreeLevel: form.degreeLevel,

        degreeNameTh: form.degreeNameTh,

        degreeNameEn: form.degreeNameEn,

        degreeAbbrTh: form.degreeAbbrTh,

        degreeAbbrEn: form.degreeAbbrEn,

        status: form.status,

        description: form.description,
      }

      await curriculumService.update(
        editingId.value,
        payload,
      )
      savedId = editingId.value
    } else {
      const created = await curriculumService.create(form)
      savedId = created.data.curriculumId
    }
  } catch {
    errorMessage.value = 'บันทึกข้อมูลไม่สำเร็จ'
    return
  }

  if (tqf2File.value) {
    try {
      await curriculumService.uploadTqf2File(savedId, tqf2File.value)
    } catch {
      errorMessage.value = 'บันทึกหลักสูตรแล้ว แต่แนบไฟล์ มคอ.2 ไม่สำเร็จ'
    }
  }

  isFormOpen.value = false

  await loadCurriculums()
}

/**
 * ลบหลักสูตร
 */
const deleteCurriculum = async (id: number) => {
  const confirmed = await confirm(
    'ต้องการลบหลักสูตรนี้หรือไม่?',
  )

  if (!confirmed) return

  try {
    await curriculumService.remove(id)

    await loadCurriculums()
  } catch {
    errorMessage.value =
      'ลบข้อมูลไม่สำเร็จ อาจมีข้อมูลอื่นใช้งานหลักสูตรนี้อยู่'
  }
}

/**
 * จัดการสาขา
 */
const manageMajors = (curriculumId: number) =>
  router.push(`/curriculums/${curriculumId}/majors`)

useAutoFilter(search, loadCurriculums)

watch(degreeLevel, loadCurriculums)

onMounted(() => {
  loadCurriculums()
})
</script>

<template>
  <section
    class="min-w-0 space-y-5 text-base text-slate-900"
  >
    <!-- PDF Error -->
    <p
      v-if="pdfError"
      class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-base text-red-700"
    >
      {{ pdfError }}
    </p>

    <!-- Header -->
    <div
      class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between"
    >
      <div>
        <h1
          class="text-2xl font-semibold text-slate-900"
        >
          จัดการหลักสูตร
        </h1>

        <p
          class="mt-1 text-base text-slate-500"
        >
          ข้อมูลหลักสูตรภายในคณะ
        </p>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <ReportPdfActions
          :loading="pdfLoading"
          @preview="previewPdf"
          @print="printPdf"
          @download="exportPdf"
        />
        <button
          v-if="canManage"
          type="button"
          class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-200"
          @click="openCreateForm"
        >
          + เพิ่มหลักสูตร
        </button>
      </div>
    </div>

    <!-- Search -->
    <div
      class="rounded-2xl border border-blue-200 bg-blue-50/60 p-5 shadow-sm ring-1 ring-blue-100/70"
    >
      <div
        class="grid gap-4 lg:grid-cols-2"
      >
        <div>
          <label
            for="curriculum-search"
            class="mb-2 block text-base font-medium text-slate-700"
          >
            ค้นหาหลักสูตร
          </label>

          <input
            id="curriculum-search"
            v-model="search"
            type="text"
            placeholder="ค้นหารหัสหลักสูตร / ชื่อหลักสูตร"
            class="min-h-11 w-full rounded-xl border border-blue-200 bg-white px-4 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            @keyup.enter="loadCurriculums"
          />
        </div>

        <div>
          <label
            for="degree-level"
            class="mb-2 block text-base font-medium text-slate-700"
          >
            ระดับหลักสูตร
          </label>

          <select
            id="degree-level"
            v-model="degreeLevel"
            class="min-h-11 w-full rounded-xl border border-blue-200 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          >
            <option :value="null">
              ทุกระดับหลักสูตร
            </option>

            <option
              v-for="level in DEGREE_LEVELS"
              :key="level.value"
              :value="level.value"
            >
              {{ level.label }}
            </option>
          </select>
        </div>
      </div>
    </div>

    <!-- Table -->
    <div
      class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm"
    >
      <div class="overflow-x-auto">
        <table
          class="min-w-full border-collapse"
        >
          <thead>
            <tr
              class="border-b border-slate-200"
            >
              <th
                class="whitespace-nowrap px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                รหัสหลักสูตร
              </th>

              <th
                class="min-w-56 px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                ชื่อหลักสูตร
              </th>

              <th
                class="whitespace-nowrap px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                ปีที่ปรับปรุงหลักสูตร
              </th>

              <th
                class="whitespace-nowrap px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                ปีที่เริ่มใช้
              </th>

              <th
                class="min-w-56 px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                วันที่สภามหาวิทยาลัยเห็นชอบ
              </th>

              <th
                class="whitespace-nowrap px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                ระดับหลักสูตร
              </th>

              <th
                class="min-w-52 px-4 py-4 text-left text-base font-semibold text-slate-700"
              >
                วุฒิการศึกษา
              </th>

              <th
                class="whitespace-nowrap px-4 py-4 text-center text-base font-semibold text-slate-700"
              >
                สถานะ
              </th>

              <th
                class="whitespace-nowrap px-4 py-4 text-right text-base font-semibold text-slate-700"
              >
                จัดการ
              </th>
            </tr>
          </thead>

          <tbody
            class="divide-y divide-slate-100"
          >
            <tr v-if="loading">
              <td
                colspan="9"
                class="px-4 py-10 text-center text-base text-slate-500"
              >
                กำลังโหลดข้อมูล...
              </td>
            </tr>

            <tr
              v-else-if="curriculums.length === 0"
            >
              <td
                colspan="9"
                class="px-4 py-10 text-center text-base text-slate-500"
              >
                ไม่พบข้อมูล
              </td>
            </tr>

            <tr
              v-for="item in curriculums"
              v-else
              :key="item.curriculumId"
              class="transition hover:bg-blue-50/30"
            >
              <td
                class="whitespace-nowrap px-4 py-4 text-base text-slate-700"
              >
                {{ item.curriculumCode }}
              </td>

              <td
                class="px-4 py-4 text-base font-medium text-slate-900"
              >
                {{ item.curriculumNameTh }}
              </td>

              <td
                class="whitespace-nowrap px-4 py-4 text-base text-slate-700"
              >
                {{ item.curriculumYear }}
              </td>

              <td
                class="whitespace-nowrap px-4 py-4 text-base text-slate-700"
              >
                {{ item.startAcademicYear }}
              </td>

              <td class="whitespace-nowrap px-4 py-4 text-base text-slate-700">
                {{ formatCouncilApprovalDate(item.councilApprovalDate) }}
              </td>

              <td
                class="whitespace-nowrap px-4 py-4 text-base text-slate-700"
              >
                {{ degreeLevelLabel(item.degreeLevel) }}
              </td>

<td class="px-4 py-4 text-base text-slate-700">
  <div class="leading-6">
    {{ item.degreeNameTh }}
  </div>

  <div class="mt-0.5 text-sm text-slate-400">
    {{ item.degreeAbbrTh }}
  </div>
</td>

              <td
                class="whitespace-nowrap px-4 py-4 text-center"
              >
                <span
                  :class="[
                    'inline-flex items-center rounded-full px-3 py-1 text-sm font-medium',
                    item.status === 'ACTIVE'
                      ? 'bg-emerald-50 text-emerald-700 ring-1 ring-inset ring-emerald-200'
                      : 'bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-200',
                  ]"
                >
                  {{
                    item.status === 'ACTIVE'
                      ? 'กำลังใช้งาน'
                      : 'ปิดหลักสูตร'
                  }}
                </span>
              </td>

              <td
                class="whitespace-nowrap px-4 py-4 text-right"
              >
                <div
                  class="flex items-center justify-end gap-2"
                >
                  <!-- <button
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center gap-1.5 rounded-xl border border-slate-200 bg-white px-3.5 text-base font-medium text-slate-700 transition hover:border-slate-300 hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-slate-200"
                    title="ดูเอกสารแนบ มคอ.2 / แนวทางอาชีพ / เทียบหลักสูตร"
                    @click="openCurriculumDocuments(item)"
                  >
                    <FileText class="h-4 w-4 text-blue-600" />
                    <span>เอกสารแนบ</span>
                  </button> -->

                  <button
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-200"
                    @click="
                      manageMajors(
                        item.curriculumId,
                      )
                    "
                  >
                  
                    จัดการสาขา
                  </button>

                  <button
                    v-if="canManage"
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:border-blue-300 hover:bg-blue-100"
                    @click="openEditForm(item)"
                  >
                    แก้ไข
                  </button>

                  <button
                    v-if="canManage"
                    type="button"
                    class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:border-red-300 hover:bg-red-100"
                    @click="
                      deleteCurriculum(
                        item.curriculumId,
                      )
                    "
                  >
                    ลบ
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- Modal -->
    <div
      v-if="canManage && isFormOpen"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4 backdrop-blur-sm"
    >
      <div
        class="max-h-[90vh] w-full max-w-4xl overflow-y-auto rounded-2xl border border-slate-200 bg-white shadow-2xl"
      >
        <!-- Modal Header -->
        <div
          class="sticky top-0 z-10 flex items-center justify-between border-b border-slate-200 bg-white px-6 py-5"
        >
          <div>
            <h2
              class="text-xl font-semibold text-slate-900"
            >
              {{
                editingId
                  ? 'แก้ไขหลักสูตร'
                  : 'เพิ่มหลักสูตร'
              }}
            </h2>

            <p
              class="mt-1 text-base text-slate-500"
            >
              กรอกข้อมูลหลักสูตรให้ครบถ้วน
            </p>
          </div>

          <button
            type="button"
            class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-200 bg-white px-4 text-base font-medium text-slate-600 transition hover:bg-slate-50"
            @click="isFormOpen = false"
          >
            ปิด
          </button>
        </div>

        <!-- Form -->
        <form
          class="grid grid-cols-1 gap-5 p-6 md:grid-cols-2"
          @submit.prevent="submitForm"
        >
          <!-- Curriculum Code -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              รหัสหลักสูตร
            </label>

            <input
              v-model="form.curriculumCode"
              required
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />
          </div>

          <!-- Curriculum Year -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ปีหลักสูตร
            </label>

            <input
              v-model.number="form.curriculumYear"
              type="number"
              required
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />

            <p
              class="mt-1 text-sm text-slate-400"
            >
              ปีปัจจุบัน: {{ CURRENT_YEAR }}
            </p>
          </div>

          <!-- Curriculum Name TH -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ชื่อหลักสูตรภาษาไทย
            </label>

            <input
              v-model="form.curriculumNameTh"
              required
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />
          </div>

          <!-- Curriculum Name EN -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ชื่อหลักสูตรภาษาอังกฤษ
            </label>

            <input
              v-model="form.curriculumNameEn"
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />
          </div>

          <!-- Start Academic Year -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ปีที่เริ่มใช้
            </label>

            <input
              v-model.number="form.startAcademicYear"
              type="number"
              required
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />

            <p
              class="mt-1 text-sm text-slate-400"
            >
              ปีปัจจุบัน: {{ CURRENT_YEAR }}
            </p>
          </div>

          <div class="md:col-span-2">
            <label class="mb-2 block text-base font-medium text-slate-700">
              วันที่สภามหาวิทยาลัยราชภัฏกาญจนบุรีให้ความเห็นชอบหลักสูตร
            </label>
            <input
              v-model="form.councilApprovalDate"
              type="date"
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />
          </div>

          <!-- Degree Level -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ระดับหลักสูตร
            </label>

            <select
              v-model="form.degreeLevel"
              required
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
              @change="handleDegreeLevelChange"
            >
              <option
                v-for="level in DEGREE_LEVELS"
                :key="level.value"
                :value="level.value"
              >
                {{ level.label }}
              </option>
            </select>
          </div>

          <!-- Status -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              สถานะ
            </label>

            <select
              v-model="form.status"
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            >
              <option value="ACTIVE">
                กำลังใช้งาน
              </option>

              <option value="INACTIVE">
                ปิดหลักสูตร
              </option>
            </select>
          </div>

          <!-- Degree Type -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ประเภทชื่อปริญญา
            </label>

            <select
              v-model="degreeType"
              class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-4 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
              @change="handleDegreeTypeChange"
            >
              <option value="SCIENCE">
                วิทยาศาสตร์
              </option>

              <option value="EDUCATION">
                ครุศาสตร์
              </option>

              <option value="CUSTOM">
                กำหนดเอง
              </option>
            </select>

            <p
              v-if="degreeType === 'CUSTOM'"
              class="mt-2 text-sm text-slate-500"
            >
              สามารถกำหนดชื่อปริญญาและอักษรย่อได้เอง
            </p>
          </div>

          <!-- Degree Name TH -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ชื่อปริญญา ภาษาไทย
            </label>

            <input
              v-model="form.degreeNameTh"
              required
              :readonly="degreeType !== 'CUSTOM'"
              :class="[
                'min-h-11 w-full rounded-xl border px-4 text-base outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100',
                degreeType !== 'CUSTOM'
                  ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-600'
                  : 'border-slate-300 bg-white text-slate-900',
              ]"
            />
          </div>

          <!-- Degree Name EN -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              ชื่อปริญญา ภาษาอังกฤษ
            </label>

            <input
              v-model="form.degreeNameEn"
              :readonly="degreeType !== 'CUSTOM'"
              :class="[
                'min-h-11 w-full rounded-xl border px-4 text-base outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100',
                degreeType !== 'CUSTOM'
                  ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-600'
                  : 'border-slate-300 bg-white text-slate-900',
              ]"
            />
          </div>

          <!-- Degree Abbr TH -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              อักษรย่อปริญญา ภาษาไทย
            </label>

            <input
              v-model="form.degreeAbbrTh"
              required
              :readonly="degreeType !== 'CUSTOM'"
              :class="[
                'min-h-11 w-full rounded-xl border px-4 text-base outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100',
                degreeType !== 'CUSTOM'
                  ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-600'
                  : 'border-slate-300 bg-white text-slate-900',
              ]"
            />
          </div>

          <!-- Degree Abbr EN -->
          <div>
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              อักษรย่อปริญญา ภาษาอังกฤษ
            </label>

            <input
              v-model="form.degreeAbbrEn"
              :readonly="degreeType !== 'CUSTOM'"
              :class="[
                'min-h-11 w-full rounded-xl border px-4 text-base outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100',
                degreeType !== 'CUSTOM'
                  ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-600'
                  : 'border-slate-300 bg-white text-slate-900',
              ]"
            />
          </div>

          <!-- Description -->
          <div class="md:col-span-2">
            <label
              class="mb-2 block text-base font-medium text-slate-700"
            >
              รายละเอียด
            </label>

            <textarea
              v-model="form.description"
              rows="3"
              class="w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            />
          </div>

          <!-- TQF2 File -->
          <section class="rounded-xl border border-slate-200 bg-slate-50 p-4 md:col-span-2">
            <div class="mb-3">
              <h3 class="m-0 text-base font-bold text-slate-900">ไฟล์ มคอ.2</h3>
              <p class="mt-1 text-sm font-normal text-slate-500">
                เล่ม มคอ.2 ของหลักสูตรนี้ แนบครั้งเดียวใช้ร่วมกันทุกวิชาเอก / สาขา · PDF 1 ไฟล์
              </p>
            </div>

            <div v-if="existingTqf2Files.length" class="mb-3 grid gap-2">
              <div
                v-for="filePath in existingTqf2Files"
                :key="filePath"
                class="flex min-w-0 items-center justify-between gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2"
              >
                <span class="min-w-0 truncate font-medium text-slate-800" :title="storedFileName(filePath)">
                  {{ storedFileName(filePath) }}
                </span>
                <div class="flex shrink-0 items-center gap-1.5">
                  <button
                    type="button"
                    class="inline-flex items-center gap-1 rounded-lg border border-blue-200 bg-blue-50 px-2.5 py-1.5 text-sm font-semibold text-blue-700 hover:bg-blue-100"
                    title="เปิดดูเอกสาร"
                    @click="previewTqf2File(filePath)"
                  >
                    <FileText class="h-4 w-4" />
                    เปิดดู
                  </button>
                  <button
                    type="button"
                    class="rounded-lg border border-red-200 bg-red-50 px-2.5 py-1.5 text-sm font-semibold text-red-700 hover:bg-red-100"
                    @click="removeTqf2File(filePath)"
                  >
                    ลบ
                  </button>
                </div>
              </div>
            </div>

            <input
              :key="tqf2InputKey"
              type="file"
              accept=".pdf,application/pdf"
              @change="selectTqf2File"
            />
            <p v-if="tqf2File" class="mt-2 text-sm font-normal text-slate-500">
              เลือก {{ tqf2File.name }} (จะอัปโหลดเมื่อกดบันทึก{{ existingTqf2Files.length ? ' และแทนที่ไฟล์เดิม' : '' }})
            </p>
          </section>

          <!-- Buttons -->
          <div
            class="flex flex-wrap items-center justify-end gap-3 border-t border-slate-200 pt-5 md:col-span-2"
          >
            <button
              type="button"
              class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50"
              @click="isFormOpen = false"
            >
              ยกเลิก
            </button>

            <button
              type="submit"
              class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-5 text-base font-medium text-white transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-200"
            >
              บันทึก
            </button>
          </div>
        </form>
      </div>
    </div>

    <!-- Document Viewer Modal -->
    <DocumentViewerModal
      v-model="docModalOpen"
      :title="docModalTitle"
      :documents="docModalFiles"
    />
  </section>
</template>

