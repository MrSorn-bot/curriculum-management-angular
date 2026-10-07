<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import UserBreadcrumb from '@/components/UserBreadcrumb.vue'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { resolveBackendUrl } from '@/config/apiConfig'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import type { CurriculumTransfer } from '@/models/curriculum-transfer'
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
  <section class="grid gap-6">
    <UserBreadcrumb :items="[{ label: 'หน้าหลัก', to: '/browse' }, { label: 'เอกสารเทียบหลักสูตร' }]" />

    <header>
      <p class="mb-1 font-semibold text-blue-700">ข้อมูลการเทียบ</p>
      <h1 class="m-0 text-3xl font-bold text-slate-900">เอกสารการเทียบหลักสูตรเก่า–ใหม่</h1>
      <p class="mt-2 text-base text-slate-500">
        ค้นหาและเปิดดูเอกสารผลการเทียบที่คณะจัดเก็บไว้ในระบบ
      </p>
    </header>

    <div class="rounded-xl border border-blue-200 bg-blue-50/50 p-4">
      <input
        v-model="search"
        type="search"
        placeholder="ค้นหาชื่อ รหัส หรือปีหลักสูตร"
        class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3"
      />
    </div>

    <p v-if="errorMessage" class="browse-error">{{ errorMessage }}</p>

    <div v-if="loading" class="rounded-xl border border-slate-200 bg-white px-6 py-12 text-center text-slate-500">
      กำลังโหลดข้อมูล...
    </div>

    <div v-else-if="!visibleItems.length" class="rounded-xl border border-dashed border-slate-300 bg-white px-6 py-12 text-center text-slate-500">
      ไม่พบเอกสารการเทียบหลักสูตร
    </div>

    <div v-else class="grid gap-4">
      <article
        v-for="item in visibleItems"
        :key="item.curriculumTransferId"
        class="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm"
      >
        <div class="grid gap-4 lg:grid-cols-[1fr_auto_1fr] lg:items-center">
          <div>
            <span class="text-sm font-semibold text-slate-500">หลักสูตรเก่า</span>
            <strong class="mt-1 block text-slate-900">{{ item.oldCurriculumNameTh }}</strong>
            <span class="mt-1 block text-sm text-slate-500">
              {{ item.oldCurriculumCode }} · พ.ศ. {{ item.oldCurriculumYear }}
            </span>
          </div>

          <div class="text-center text-xl font-bold text-blue-600">→</div>

          <div>
            <span class="text-sm font-semibold text-slate-500">หลักสูตรใหม่</span>
            <strong class="mt-1 block text-slate-900">{{ item.newCurriculumNameTh }}</strong>
            <span class="mt-1 block text-sm text-slate-500">
              {{ item.newCurriculumCode }} · พ.ศ. {{ item.newCurriculumYear }}
            </span>
          </div>
        </div>

        <div class="mt-5 border-t border-slate-100 pt-4">
          <h2 class="m-0 text-base font-bold text-slate-900">เอกสารแนบ</h2>
          <div v-if="filesOf(item).length" class="mt-3 flex flex-wrap gap-2">
            <a
              v-for="filePath in filesOf(item)"
              :key="filePath"
              :href="resolveBackendUrl(filePath)"
              target="_blank"
              rel="noopener"
              class="inline-flex min-h-10 items-center rounded-xl border border-blue-200 bg-blue-50 px-3 font-semibold text-blue-700 hover:bg-blue-100"
            >
              เปิด {{ storedFileName(filePath) }}
            </a>
          </div>
          <p v-else class="mt-2 text-slate-500">ยังไม่มีไฟล์เอกสาร</p>
        </div>
      </article>
    </div>
  </section>
</template>
