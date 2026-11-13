<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import UserBreadcrumb from '@/components/UserBreadcrumb.vue'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { resolveBackendUrl } from '@/config/apiConfig'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import DocumentViewerModal, { type DocumentItem } from '@/components/DocumentViewerModal.vue'
import type { CurriculumTransfer } from '@/models/curriculum-transfer'
import { ArrowRight, Eye, Download, ExternalLink } from 'lucide-vue-next'
import './browse.css'

const items = ref<CurriculumTransfer[]>([])
const loading = ref(false)
const errorMessage = ref('')
const search = ref('')

const docModalOpen = ref(false)
const docModalTitle = ref('')
const docModalFiles = ref<DocumentItem[]>([])
const docModalIndex = ref(0)

const previewSingleDocument = (filePath: string, item: CurriculumTransfer) => {
  docModalTitle.value = `เทียบหลักสูตร: ${item.oldCurriculumCode} -> ${item.newCurriculumCode}`
  docModalFiles.value = [
    {
      filePath,
      fileName: storedFileName(filePath),
      category: 'comparison',
      categoryLabel: 'เทียบหลักสูตร',
      title: `เทียบ: ${item.oldCurriculumNameTh} -> ${item.newCurriculumNameTh}`,
    },
  ]
  docModalIndex.value = 0
  docModalOpen.value = true
}

const previewAllTransferDocuments = (item: CurriculumTransfer) => {
  const files = filesOf(item)
  if (!files.length) return
  docModalTitle.value = `เอกสารเทียบหลักสูตร: ${item.oldCurriculumCode} -> ${item.newCurriculumCode}`
  docModalFiles.value = files.map((filePath) => ({
    filePath,
    fileName: storedFileName(filePath),
    category: 'comparison',
    categoryLabel: 'เทียบหลักสูตร',
    title: storedFileName(filePath),
  }))
  docModalIndex.value = 0
  docModalOpen.value = true
}

const downloadFile = (filePath: string) => {
  const link = document.createElement('a')
  link.href = resolveBackendUrl(filePath)
  link.download = storedFileName(filePath)
  link.target = '_blank'
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
}

const visibleItems = computed(() => {
  const keyword = search.value.trim().toLowerCase()
  const activeItems = items.value.filter((item) => item.status === 'ACTIVE')
  if (!keyword) return activeItems

  return activeItems.filter((item) =>
    [
      item.oldCurriculumCode,
      item.oldCurriculumNameTh,
      item.oldCurriculumYear,
      item.newCurriculumCode,
      item.newCurriculumNameTh,
      item.newCurriculumYear,
    ]
      .join(' ')
      .toLowerCase()
      .includes(keyword),
  )
})

const filesOf = (item: CurriculumTransfer) =>
  splitStoredFilePaths(item.comparisonFilePaths)

onMounted(async () => {
  loading.value = true
  try {
    const response = await curriculumTransferService.getAll({
      status: 'ACTIVE',
      pageIndex: 1,
      pageSize: 500,
    })
    items.value = response.data.data
  } catch {
    errorMessage.value = 'ไม่สามารถโหลดเอกสารการเทียบหลักสูตรได้'
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <section class="browse-page comparison-page grid gap-6">
    <UserBreadcrumb :items="[{ label: 'หน้าหลัก', to: '/browse' }, { label: 'เอกสารเทียบหลักสูตร' }]" />

    <header class="browse-header">
      <div>
        <p class="browse-eyebrow">ข้อมูลการเทียบ</p>
        <h1 class="browse-page-title">เอกสารเทียบหลักสูตร</h1>
        <p class="browse-page-description">
        ค้นหาและเปิดดูเอกสารผลการเทียบที่คณะจัดเก็บไว้ในระบบ
        </p>
      </div>
    </header>

    <div class="browse-toolbar" role="search" aria-label="ค้นหาเอกสารเทียบหลักสูตร">
      <input
        v-model="search"
        type="search"
        placeholder="ค้นหาชื่อ รหัส หรือปีหลักสูตร"
        aria-label="ค้นหาชื่อ รหัส หรือปีหลักสูตร"
        class="wide"
      />
    </div>

    <p v-if="errorMessage" class="browse-error">{{ errorMessage }}</p>

    <div v-if="loading" class="browse-table-card browse-state state-loading">
      กำลังโหลดข้อมูล...
    </div>

    <div v-else-if="!visibleItems.length" class="browse-table-card browse-state">
      ไม่พบเอกสารการเทียบหลักสูตร
    </div>

    <div v-else class="grid gap-4">
      <article
        v-for="item in visibleItems"
        :key="item.curriculumTransferId"
        class="browse-card comparison-card"
      >
        <div class="comparison-route">
          <div class="comparison-side">
            <span class="text-sm font-semibold text-slate-500">หลักสูตรเก่า</span>
            <strong>{{ item.oldCurriculumNameTh }}</strong>
            <span class="mt-1 block text-sm text-slate-500">
              {{ item.oldCurriculumCode }} · พ.ศ. {{ item.oldCurriculumYear }}
            </span>
          </div>

          <div class="comparison-direction" aria-hidden="true">
            <ArrowRight :size="18" />
          </div>

          <div class="comparison-side">
            <span class="text-sm font-semibold text-slate-500">หลักสูตรใหม่</span>
            <strong>{{ item.newCurriculumNameTh }}</strong>
            <span class="mt-1 block text-sm text-slate-500">
              {{ item.newCurriculumCode }} · พ.ศ. {{ item.newCurriculumYear }}
            </span>
          </div>
        </div>

        <div class="browse-section border-t border-slate-200 pt-4">
          <div class="flex flex-wrap items-center justify-between gap-2 mb-3">
            <h2 class="browse-section-title !mb-0">เอกสารแนบ</h2>
            <button
              v-if="filesOf(item).length > 1"
              type="button"
              class="inline-flex items-center gap-1.5 rounded-lg border border-blue-200 bg-blue-50 px-3 py-1.5 text-xs font-semibold text-blue-700 transition hover:bg-blue-100"
              @click="previewAllTransferDocuments(item)"
            >
              <Eye class="h-3.5 w-3.5" />
              เปิดดูทั้งหมด ({{ filesOf(item).length }})
            </button>
          </div>

          <div v-if="filesOf(item).length" class="grid gap-2 sm:grid-cols-2">
            <div
              v-for="filePath in filesOf(item)"
              :key="filePath"
              class="flex flex-wrap items-center justify-between gap-2.5 rounded-xl border border-slate-200 bg-slate-50/70 p-3 transition hover:border-blue-200 hover:bg-blue-50/20"
            >
              <div class="flex items-center gap-2.5 min-w-0">
                <div class="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-blue-100 text-xs font-bold text-blue-700">
                  PDF
                </div>
                <div class="min-w-0">
                  <p class="truncate text-sm font-semibold text-slate-800" :title="storedFileName(filePath)">
                    {{ storedFileName(filePath) }}
                  </p>
                  <p class="text-[11px] text-slate-500">เอกสารเทียบหลักสูตร</p>
                </div>
              </div>

              <div class="flex items-center gap-1.5 shrink-0">
                <button
                  type="button"
                  class="inline-flex items-center gap-1 rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-blue-700"
                  @click="previewSingleDocument(filePath, item)"
                >
                  <Eye class="h-3.5 w-3.5" />
                  เปิดดู
                </button>
                <button
                  type="button"
                  class="inline-flex items-center gap-1 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5 text-xs font-semibold text-slate-700 transition hover:bg-slate-100"
                  title="ดาวน์โหลด"
                  @click="downloadFile(filePath)"
                >
                  <Download class="h-3.5 w-3.5" />
                </button>
                <a
                  :href="resolveBackendUrl(filePath)"
                  target="_blank"
                  rel="noopener"
                  class="inline-flex items-center gap-1 rounded-lg border border-slate-200 bg-white px-2.5 py-1.5 text-xs font-semibold text-slate-700 transition hover:bg-slate-100"
                  title="เปิดในแท็บใหม่"
                >
                  <ExternalLink class="h-3.5 w-3.5" />
                </a>
              </div>
            </div>
          </div>
          <p v-else class="text-slate-500 text-sm">ยังไม่มีไฟล์เอกสาร</p>
        </div>
      </article>
    </div>

    <!-- Document Viewer Modal -->
    <DocumentViewerModal
      v-model="docModalOpen"
      :title="docModalTitle"
      :documents="docModalFiles"
      :initial-index="docModalIndex"
    />
  </section>
</template>
