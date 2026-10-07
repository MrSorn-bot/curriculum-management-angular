<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import UserBreadcrumb from '@/components/UserBreadcrumb.vue'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { resolveBackendUrl } from '@/config/apiConfig'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import type { CurriculumTransfer } from '@/models/curriculum-transfer'
import { ArrowRight, FileText } from 'lucide-vue-next'
import './browse.css'

const items = ref<CurriculumTransfer[]>([])
const loading = ref(false)
const errorMessage = ref('')
const search = ref('')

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
          <h2 class="browse-section-title">เอกสารแนบ</h2>
          <div v-if="filesOf(item).length" class="comparison-files">
            <a
              v-for="filePath in filesOf(item)"
              :key="filePath"
              :href="resolveBackendUrl(filePath)"
              target="_blank"
              rel="noopener"
              class="browse-link secondary gap-2"
            >
              <FileText :size="16" aria-hidden="true" />
              เปิด {{ storedFileName(filePath) }}
            </a>
          </div>
          <p v-else class="mt-2 text-slate-500">ยังไม่มีไฟล์เอกสาร</p>
        </div>
      </article>
    </div>
  </section>
</template>
