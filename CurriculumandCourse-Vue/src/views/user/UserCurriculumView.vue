<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import BrowsePagination from '@/components/BrowsePagination.vue'
import { useAutoFilter } from '@/composables/useAutoFilter'
import type { Curriculum } from '@/models/curriculum'
import { curriculumService } from '@/services/curriculumService'
import { DEGREE_LEVELS, degreeLevelLabel } from '@/constants/appConstants'
import type { DegreeLevel } from '@/models/curriculum'
import UserBreadcrumb from '@/components/UserBreadcrumb.vue'
import './browse.css'

const curriculums = ref<Curriculum[]>([])
const search = ref('')
const year = ref<number | null>(null)
const degreeLevel = ref<DegreeLevel | null>(null)
const status = ref<string | null>(null)
const pageIndex = ref(1)
const pageSize = 20
const totalPages = ref(0)
const totalCount = ref(0)
const loading = ref(false)
const errorMessage = ref('')

const setYear = (event: Event) => {
  const value = (event.target as HTMLInputElement).value
  year.value = value ? Number(value) : null
}

const loadCurriculums = async () => {
  loading.value = true
  errorMessage.value = ''
  try {
    const response = await curriculumService.getAll({
      search: search.value || null,
      year: year.value,
      degreeLevel: degreeLevel.value,
      status: status.value,
      pageIndex: pageIndex.value,
      pageSize,
    })
    curriculums.value = response.data.data
    totalPages.value = response.data.totalPages
    totalCount.value = response.data.totalCount
  } catch {
    curriculums.value = []
    errorMessage.value = 'ไม่สามารถโหลดข้อมูลหลักสูตรได้ กรุณาลองใหม่อีกครั้ง'
  } finally {
    loading.value = false
  }
}

const applyFilter = () => {
  pageIndex.value = 1
  void loadCurriculums()
}

const changePage = (page: number) => {
  pageIndex.value = page
  void loadCurriculums()
}

useAutoFilter(search, applyFilter)
watch([year, degreeLevel, status], applyFilter)
onMounted(loadCurriculums)
</script>

<template>
  <section class="browse-page curriculum-page grid gap-6 text-slate-900">
    <UserBreadcrumb :items="[{ label: 'หน้าหลัก', to: '/browse' }, { label: 'หลักสูตร' }]" />
    <header class="browse-header">
      <div>
        <p class="browse-eyebrow">ข้อมูลการศึกษา</p>
        <h1 class="browse-page-title">หลักสูตร</h1>
        <p class="browse-page-description">ค้นหาและดูข้อมูลหลักสูตรของคณะวิทยาศาสตร์และเทคโนโลยี</p>
      </div>
    </header>

    <div class="browse-toolbar" role="search" aria-label="ค้นหาและกรองหลักสูตร">
      <input
        v-model="search"
        class="wide"
        type="search"
        placeholder="ค้นหารหัสหรือชื่อหลักสูตร"
        aria-label="ค้นหารหัสหรือชื่อหลักสูตร"
      />
      <input
        aria-label="ปีหลักสูตร"
        :value="year ?? ''"
        type="number"
        min="2400"
        max="2700"
        placeholder="ปีหลักสูตร"
        @input="setYear"
      />
      <select
        v-model="degreeLevel"
        aria-label="ระดับหลักสูตร"
      >
        <option :value="null">ทุกระดับหลักสูตร</option>
        <option v-for="level in DEGREE_LEVELS" :key="level.value" :value="level.value">
          {{ level.label }}
        </option>
      </select>
      <select
        v-model="status"
        aria-label="สถานะหลักสูตร"
      >
        <option :value="null">ทุกสถานะ</option>
        <option value="ACTIVE">ใช้งาน</option>
        <option value="INACTIVE">ไม่ใช้งาน</option>
      </select>
    </div>

    <div
      v-if="errorMessage"
      class="browse-error"
    >
      {{ errorMessage }}
    </div>
    <div
      v-if="loading"
      class="browse-table-card browse-state state-loading"
    >
      กำลังโหลดข้อมูล...
    </div>
    <div
      v-else-if="curriculums.length === 0"
      class="browse-table-card browse-state"
    >
      ไม่พบข้อมูล
    </div>
    <div v-else class="browse-results">
      <article
        v-for="item in curriculums"
        :key="item.curriculumId"
        class="browse-result-card"
      >
        <span class="result-code">{{
          item.curriculumCode
        }}</span>
        <h2>{{ item.curriculumNameTh }}</h2>
        <div class="text-base text-slate-500">{{ item.curriculumNameEn || '-' }}</div>
        <div class="result-meta">
          <span class="curriculum-year">พ.ศ. {{ item.curriculumYear }}</span>
          <span>{{ degreeLevelLabel(item.degreeLevel) }}</span>
          <span>เริ่มใช้ {{ item.startAcademicYear }}</span>
        </div>
        <div class="result-footer">
          <span
            class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold"
            :class="
              item.status === 'ACTIVE' ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'
            "
          >
            {{ item.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
          </span>
          <RouterLink
            class="browse-link"
            :to="`/browse/curriculums/${item.curriculumId}`"
            >ดูรายละเอียด</RouterLink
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
  </section>
</template>
