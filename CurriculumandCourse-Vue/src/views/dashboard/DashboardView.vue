<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { courseService } from '@/services/courseService'
import { curriculumService } from '@/services/curriculumService'
import { lecturerService } from '@/services/lecturerService'
import { majorService } from '@/services/majorService'
import { useAuthStore } from '@/stores/auth'

const authStore = useAuthStore()
const displayName = computed(
  () => authStore.user?.fullName || authStore.user?.userName || 'ผู้ใช้งาน',
)
const roleText = computed(() => (authStore.user?.roles ?? []).join(', ') || '-')

const summaryCards = ref([
  { label: 'หลักสูตร', value: null as number | null },
  { label: 'วิชาเอก / สาขา', value: null as number | null },
  { label: 'รายวิชา', value: null as number | null },
  { label: 'อาจารย์', value: null as number | null },
])
const summaryLoading = ref(true)
const summaryError = ref(false)

type SummaryResponse = { data: { totalCount: number } }

function applySummaryResult(
  index: number,
  result: PromiseSettledResult<SummaryResponse>,
) {
  const card = summaryCards.value[index]
  if (!card) return

  if (result.status === 'fulfilled') {
    card.value = result.value.data.totalCount
  } else {
    summaryError.value = true
  }
}

async function loadSummary() {
  const results = await Promise.allSettled([
    curriculumService.getAll({ pageIndex: 1, pageSize: 1 }),
    majorService.getAll({ pageIndex: 1, pageSize: 1 }),
    courseService.getAll({ pageIndex: 1, pageSize: 1 }),
    lecturerService.getAll({ pageIndex: 1, pageSize: 1 }),
  ])

  results.forEach((result, index) => applySummaryResult(index, result))
  summaryLoading.value = false
}

onMounted(loadSummary)

const quickActions = [
  {
    title: 'หลักสูตรและโครงสร้าง',
    description: 'จัดการหลักสูตร วิชาเอก หมวดวิชา กลุ่มวิชา และโครงสร้างรายวิชา',
    to: '/curriculums',
  },
  {
    title: 'รายวิชา',
    description: 'จัดการข้อมูลรายวิชา ประเภท และการนำรายวิชาไปใช้งาน',
    to: '/courses',
  },
  {
    title: 'ตรวจสอบข้อมูลซ้ำ',
    description: 'ตรวจสอบรหัส ชื่อ และข้อมูลที่มีความซ้ำหรือคล้ายคลึงกัน',
    to: '/similarity-check',
  },
  {
    title: 'เอกสารเทียบหลักสูตร',
    description: 'เลือกหลักสูตรเก่า–ใหม่และจัดเก็บเอกสารผลการเทียบ PDF',
    to: '/curriculum-transfers',
  },
  {
    title: 'คลังหน่วยกิตระยะสั้น',
    description: 'จัดการข้อมูลหลักสูตรระยะสั้นและการเทียบโอนหน่วยกิต',
    to: '/short-course-transfers',
  },
]
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900">
    <header class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
      <p class="mb-1 text-base font-semibold text-blue-700">ภาพรวมระบบ</p>
      <h1 class="m-0 text-2xl font-bold tracking-tight">หน้าหลัก</h1>
      <p class="mt-2 text-base text-slate-500">
        ยินดีต้อนรับ <strong class="text-slate-700">{{ displayName }}</strong>
        <span class="mx-1.5 text-slate-300">·</span>
        สิทธิ์ {{ roleText }}
      </p>
    </header>

    <section>
      <h2 class="mb-4 text-lg font-bold text-slate-900">ภาพรวมข้อมูล</h2>
      <div class="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <article
          v-for="card in summaryCards"
          :key="card.label"
          class="min-w-0 rounded-xl border border-blue-200 bg-blue-50/40 p-5"
        >
          <h3 class="text-base font-medium text-slate-600">{{ card.label }}</h3>
          <p v-if="summaryLoading" class="mt-2 text-base text-slate-500">กำลังโหลด...</p>
          <p v-else class="mt-2 break-words text-2xl font-bold text-blue-800">
            {{ card.value ?? '-' }}
          </p>
        </article>
      </div>
      <p v-if="summaryError" class="mt-3 text-base text-slate-500" role="status">
        ข้อมูลสรุปบางรายการยังโหลดไม่สำเร็จ
      </p>
      <p v-else-if="!summaryLoading" class="mt-3 text-base text-slate-500">
        ข้อมูลสรุปจากระบบ
      </p>
    </section>

    <section>
      <div class="mb-4">
        <h2 class="m-0 text-lg font-bold text-slate-900">เมนูใช้งานหลัก</h2>
        <p class="mt-1 text-base text-slate-500">เลือกงานที่ต้องการดำเนินการ</p>
      </div>

      <div class="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
        <RouterLink
          v-for="action in quickActions"
          :key="action.to"
          :to="action.to"
          class="group flex min-h-36 min-w-0 flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:-translate-y-0.5 hover:border-blue-300 hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-200"
        >
          <strong class="text-lg text-slate-900 group-hover:text-blue-700">{{ action.title }}</strong>
          <span class="mt-2 text-base leading-6 text-slate-500">{{ action.description }}</span>
          <span class="mt-auto pt-4 text-base font-semibold text-blue-700">เปิดเมนู</span>
        </RouterLink>
      </div>
    </section>
  </section>
</template>
