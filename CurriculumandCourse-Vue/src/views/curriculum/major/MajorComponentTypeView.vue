<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { useAppAlert } from '@/composables/useAppAlert'
import { useReportPdf } from '@/composables/useReportPdf'
import ReportPdfActions from '@/components/ReportPdfActions.vue'
import { componentGroupService } from '@/services/componentGroupService'
import { componentTypeService } from '@/services/componentTypeService'
import { majorService } from '@/services/majorService'
import DocumentViewerModal, { type DocumentItem } from '@/components/DocumentViewerModal.vue'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import { FileText, Eye, Briefcase } from 'lucide-vue-next'

import type { ComponentGroup } from '@/models/component-group'
import type { ComponentType } from '@/models/component-type'
import type { Major } from '@/models/major'

const route = useRoute()
const router = useRouter()
const alert = useAppAlert()
const { openPdf, pdfLoading, pdfError } = useReportPdf()

const majorId = computed(() => {
  const value = Number(route.params.majorId)
  return Number.isInteger(value) && value > 0 ? value : null
})

const major = ref<Major | null>(null)
const componentTypes = ref<ComponentType[]>([])
const componentGroups = ref<ComponentGroup[]>([])
const loading = ref(false)
const search = ref('')

const docModalOpen = ref(false)
const docModalTitle = ref('')
const docModalFiles = ref<DocumentItem[]>([])
const docModalInitialPath = ref<string | null>(null)

const majorTqf2Files = computed(() => splitStoredFilePaths(major.value?.tqf2FilePaths))
const majorCareerFiles = computed(() => splitStoredFilePaths(major.value?.careerFilePaths))
const hasMajorDocs = computed(() => majorTqf2Files.value.length > 0 || majorCareerFiles.value.length > 0)
const totalMajorDocsCount = computed(() => majorTqf2Files.value.length + majorCareerFiles.value.length)

const openMajorDocuments = (category?: 'tqf2' | 'career') => {
  if (!major.value) return
  const docs: DocumentItem[] = []

  majorTqf2Files.value.forEach((p) => {
    docs.push({
      filePath: p,
      fileName: storedFileName(p),
      category: 'tqf2',
      categoryLabel: 'มคอ.2',
      title: `มคอ.2 - สาขา ${major.value?.majorNameTh}`,
    })
  })

  majorCareerFiles.value.forEach((p) => {
    docs.push({
      filePath: p,
      fileName: storedFileName(p),
      category: 'career',
      categoryLabel: 'แนวทางอาชีพ',
      title: `แนวทางอาชีพ - สาขา ${major.value?.majorNameTh}`,
    })
  })

  if (!docs.length) {
    alert.info('สาขาวิชานี้ยังไม่มีเอกสารแนบ')
    return
  }

  docModalTitle.value = `เอกสารแนบของสาขา: ${major.value.majorNameTh} (${major.value.majorCode})`
  docModalFiles.value = docs
  if (category === 'tqf2' && majorTqf2Files.value.length) {
    docModalInitialPath.value = majorTqf2Files.value[0] ?? null
  } else if (category === 'career' && majorCareerFiles.value.length) {
    docModalInitialPath.value = majorCareerFiles.value[0] ?? null
  } else {
    docModalInitialPath.value = null
  }
  docModalOpen.value = true
}

const summaries = computed(() => {
  const keyword = search.value.trim().toLocaleLowerCase('th')

  return [...componentTypes.value]
    .sort((a, b) => a.sortOrder - b.sortOrder)
    .map((componentType) => {
      const groups = componentGroups.value.filter(
        (group) => group.componentTypeId === componentType.componentTypeId,
      )

      return {
        ...componentType,
        groupCount: groups.length,
        minCredits: groups.reduce((sum, group) => sum + Number(group.minCredits || 0), 0),
      }
    })
    .filter((item) => {
      if (!keyword) return true
      return item.componentTypeNameTh.toLocaleLowerCase('th').includes(keyword)
    })
})

const totalGroupCount = computed(() => componentGroups.value.length)

const openComponentType = (componentTypeId: number) => {
  if (!majorId.value) return
  router.push(`/majors/${majorId.value}/component-types/${componentTypeId}/groups`)
}

const backToMajors = () => {
  if (major.value?.curriculumId) {
    router.push(`/curriculums/${major.value.curriculumId}/majors`)
    return
  }

  router.push('/majors')
}

const previewStructurePdf = () =>
  majorId.value && openPdf(`majors/${majorId.value}/structure`, {}, 'preview')
const printStructurePdf = () =>
  majorId.value && openPdf(`majors/${majorId.value}/structure`, {}, 'print')
const downloadStructurePdf = () =>
  majorId.value && openPdf(`majors/${majorId.value}/structure`, {})

onMounted(async () => {
  if (!majorId.value) {
    alert.error('ไม่พบข้อมูลวิชาเอก / สาขา')
    router.push('/majors')
    return
  }

  loading.value = true

  try {
    const [majorResponse, componentTypeResponse, componentGroupResponse] = await Promise.all([
      majorService.getById(majorId.value),
      componentTypeService.getAll({ pageIndex: 1, pageSize: 200 }),
      componentGroupService.getAll({ majorId: majorId.value, pageIndex: 1, pageSize: 500 }),
    ])

    major.value = majorResponse.data
    componentTypes.value = componentTypeResponse.data.data
    componentGroups.value = componentGroupResponse.data.data
  } catch (error: any) {
    alert.error(error.response?.data?.message ?? 'ไม่สามารถโหลดหมวดวิชาได้')
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <section class="grid w-full min-w-0 gap-5 text-base text-slate-900">
    <nav v-if="major" class="flex flex-wrap items-center gap-2 text-base text-slate-500">
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" to="/curriculums">
        หลักสูตร
      </RouterLink>
      <span class="text-slate-300">›</span>
      <RouterLink
        class="font-semibold text-blue-700 transition hover:text-blue-800"
        :to="`/curriculums/${major.curriculumId}/majors`"
      >
        วิชาเอก / สาขา
      </RouterLink>
      <span class="text-slate-300">›</span>
      <span class="font-semibold text-slate-700">หมวดวิชา</span>
    </nav>

    <header class="flex flex-col gap-4 border-b border-slate-200 pb-5 lg:flex-row lg:items-end lg:justify-between">
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">โครงสร้างหลักสูตร</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight text-slate-900">เลือกหมวดวิชา</h1>
        <p class="mt-1.5 max-w-4xl text-base leading-6 text-slate-500">
          <template v-if="major">
            {{ major.majorNameTh }} · เลือกหมวดก่อนเพื่อแยกกลุ่มวิชาไม่ให้แสดงปนกัน
          </template>
          <template v-else>เลือกหมวดวิชาเพื่อจัดการกลุ่มวิชาและรายวิชาภายใน</template>
        </p>
      </div>

      <div class="flex flex-wrap items-center gap-2">
        <button
          v-if="hasMajorDocs"
          class="inline-flex min-h-11 shrink-0 items-center justify-center gap-1.5 rounded-xl border border-slate-200 bg-white px-3.5 text-base font-medium text-slate-700 shadow-sm transition hover:border-blue-300 hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-blue-100"
          type="button"
          title="เปิดดูเอกสาร มคอ.2 และ แนวทางอาชีพ ที่แนบไว้ตอนเพิ่มสาขา"
          @click="openMajorDocuments()"
        >
          <FileText class="h-4 w-4 text-blue-600" />
          <span>เอกสารแนบสาขา ({{ totalMajorDocsCount }})</span>
        </button>

        <ReportPdfActions
          v-if="major"
          :loading="pdfLoading"
          @preview="previewStructurePdf"
          @print="printStructurePdf"
          @download="downloadStructurePdf"
        />
        <button
          class="inline-flex min-h-11 shrink-0 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100"
          type="button"
          @click="backToMajors"
        >
          กลับไปหน้าวิชาเอก / สาขา
        </button>
      </div>
    </header>

    <p v-if="pdfError" class="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-base text-red-700">
      {{ pdfError }}
    </p>

    <section v-if="major" class="grid gap-3 sm:grid-cols-3">
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="text-base text-slate-500">วิชาเอก / สาขา</span>
        <strong class="ml-2 text-base font-semibold text-slate-900">{{ major.majorNameTh }}</strong>
      </div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="text-base text-slate-500">หมวดวิชา</span>
        <strong class="ml-2 text-base font-semibold text-slate-900">{{ componentTypes.length }} หมวด</strong>
      </div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="text-base text-slate-500">กลุ่มวิชาที่กำหนดแล้ว</span>
        <strong class="ml-2 text-base font-semibold text-slate-900">{{ totalGroupCount }} กลุ่ม</strong>
      </div>

      <!-- เอกสารแนบของวิชาเอก (มคอ.2 / แนวทางอาชีพ) -->
      <div
        v-if="hasMajorDocs"
        class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-blue-200 bg-blue-50/60 px-4 py-3 shadow-sm sm:col-span-3"
      >
        <div class="flex items-center gap-2">
          <FileText class="h-4 w-4 text-blue-700 shrink-0" />
          <span class="text-sm font-semibold text-blue-900">เอกสารที่แนบไว้ตอนเพิ่มวิชาเอก:</span>
        </div>
        <div class="flex flex-wrap items-center gap-2">
          <button
            v-if="majorTqf2Files.length"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-lg border border-amber-300 bg-white px-3 py-1.5 text-xs font-semibold text-amber-800 shadow-xs hover:bg-amber-50 transition"
            @click="openMajorDocuments('tqf2')"
          >
            <Eye class="h-3.5 w-3.5" />
            <span>มคอ.2 ({{ majorTqf2Files.length }} ไฟล์)</span>
          </button>
          <button
            v-if="majorCareerFiles.length"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-lg border border-blue-300 bg-white px-3 py-1.5 text-xs font-semibold text-blue-800 shadow-xs hover:bg-blue-50 transition"
            @click="openMajorDocuments('career')"
          >
            <Briefcase class="h-3.5 w-3.5" />
            <span>แนวทางอาชีพ ({{ majorCareerFiles.length }} ไฟล์)</span>
          </button>
        </div>
      </div>
    </section>

    <section class="rounded-xl border border-blue-200 bg-blue-50/40 p-4 shadow-sm">
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        <span>ค้นหาหมวดวิชา</span>
        <input
          v-model.trim="search"
          class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          type="search"
          placeholder="ค้นหาชื่อหมวดวิชา"
        />
      </label>
    </section>

    <div v-if="loading" class="rounded-2xl border border-slate-200 bg-white px-6 py-16 text-center text-base text-slate-500 shadow-sm">
      กำลังโหลดข้อมูล...
    </div>

    <div
      v-else-if="!summaries.length"
      class="rounded-2xl border border-dashed border-slate-300 bg-white px-6 py-16 text-center shadow-sm"
    >
      <p class="m-0 text-base font-semibold text-slate-800">ไม่พบหมวดวิชา</p>
      <p class="mt-1.5 text-base text-slate-500">ตรวจสอบข้อมูลตั้งต้นหมวดวิชา หรือเปลี่ยนคำค้นหา</p>
    </div>

    <div v-else class="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
      <article
        v-for="item in summaries"
        :key="item.componentTypeId"
        class="flex min-h-52 flex-col rounded-2xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-blue-300 hover:shadow-md"
      >
        <div class="flex items-start justify-between gap-4">
          <div class="min-w-0">
            <p class="m-0 text-base font-semibold text-blue-700">หมวดวิชา</p>
            <h2 class="mt-1 text-xl font-bold leading-7 text-slate-900">{{ item.componentTypeNameTh }}</h2>
          </div>
          <span class="rounded-full bg-blue-50 px-3 py-1 text-base font-semibold text-blue-700">
            {{ item.groupCount }} กลุ่ม
          </span>
        </div>

        <dl class="mt-5 grid gap-2 text-base text-slate-600">
          <div class="flex items-center justify-between gap-4">
            <dt>กลุ่มวิชาที่กำหนดแล้ว</dt>
            <dd class="font-semibold text-slate-900">{{ item.groupCount }}</dd>
          </div>
          <div class="flex items-center justify-between gap-4">
            <dt>หน่วยกิตขั้นต่ำรวม</dt>
            <dd class="font-semibold text-slate-900">{{ item.minCredits }}</dd>
          </div>
        </dl>

        <div class="mt-auto pt-5">
          <button
            class="inline-flex min-h-11 w-full items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700"
            type="button"
            @click="openComponentType(item.componentTypeId)"
          >
            จัดการกลุ่มวิชาในหมวดนี้
          </button>
        </div>
      </article>
    </div>

    <!-- Document Viewer Modal -->
    <DocumentViewerModal
      v-model="docModalOpen"
      :title="docModalTitle"
      :documents="docModalFiles"
      :initial-file-path="docModalInitialPath"
    />
  </section>
</template>
