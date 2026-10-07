<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { curriculumService } from '@/services/curriculumService'
import { majorService } from '@/services/majorService'
import { useAutoFilter } from '@/composables/useAutoFilter'
import { useAppAlert } from '@/composables/useAppAlert'
import type { Curriculum } from '@/models/curriculum'
import type { Major } from '@/models/major'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const alert = useAppAlert()

const curriculums = ref<Curriculum[]>([])
const majors = ref<Major[]>([])
const loading = ref(false)
const reorderingId = ref<number | null>(null)
const search = ref('')
const filterCurriculumId = ref<number | null>(null)

const canManage = computed(() => authStore.isStaff)

const contextualCurriculumId = computed(() => {
  const value = Number(route.params.curriculumId)
  return Number.isInteger(value) && value > 0 ? value : null
})

const isContextual = computed(() => contextualCurriculumId.value !== null)

const contextCurriculum = computed(
  () =>
    curriculums.value.find(
      (item) => item.curriculumId === contextualCurriculumId.value,
    ) ?? null,
)

const currentCurriculumId = computed(
  () => contextualCurriculumId.value ?? filterCurriculumId.value ?? null,
)

const loadMajors = async () => {
  loading.value = true

  try {
    const response = await majorService.getAll({
      search: search.value.trim() || null,
      curriculumId: currentCurriculumId.value,
      pageIndex: 1,
      pageSize: 200,
    })

    majors.value = response.data.data
  } catch {
    alert.error('โหลดข้อมูลสาขาวิชาไม่สำเร็จ')
  } finally {
    loading.value = false
  }
}

const openCreate = async () => {
  if (!currentCurriculumId.value) {
    alert.error('กรุณาเลือกหลักสูตรก่อนเพิ่มวิชาเอก / สาขา')
    return
  }

  await router.push({
    path: '/majors/create',
    query: {
      curriculumId: currentCurriculumId.value,
    },
  })
}

const openEdit = (item: Major) => router.push(`/majors/${item.majorId}/edit`)

const manageGroups = (majorId: number) =>
  router.push(`/majors/${majorId}/component-types`)

const manageLecturers = (majorId: number) =>
  router.push(`/curriculums/${currentCurriculumId.value}/majors/${majorId}/lecturers`)

const remove = async (item: Major) => {
  if (!confirm(`ต้องการลบสาขา “${item.majorNameTh}” ออกจากหลักสูตรนี้หรือไม่?`)) {
    return
  }

  try {
    await majorService.remove(item.majorId)
    alert.success('ลบสาขาวิชาออกจากหลักสูตรสำเร็จ')
    await loadMajors()
  } catch {
    alert.error(
      'ลบข้อมูลไม่สำเร็จ อาจมีโครงสร้างหลักสูตรหรือข้อมูลอื่นใช้งานสาขานี้อยู่',
    )
  }
}

const reorder = async (item: Major, newOrder: number) => {
  if (newOrder === item.sortOrder || reorderingId.value !== null) return
  reorderingId.value = item.majorId
  try {
    await majorService.reorder(item.majorId, newOrder)
    await loadMajors()
  } catch {
    alert.error('จัดลำดับสาขาวิชาไม่สำเร็จ')
    await loadMajors()
  } finally { reorderingId.value = null }
}

useAutoFilter(search, loadMajors)

onMounted(async () => {
  try {
    curriculums.value = (
      await curriculumService.getAll({
        pageIndex: 1,
        pageSize: 200,
      })
    ).data.data

    if (contextualCurriculumId.value !== null) {
      filterCurriculumId.value = contextualCurriculumId.value
    }

    await loadMajors()
  } catch {
    alert.error('ไม่สามารถโหลดข้อมูลหลักสูตรได้')
  }
})
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-4 text-base text-slate-900">
    <!-- Breadcrumb -->
    <nav
      v-if="isContextual"
      class="flex min-w-0 flex-wrap items-center gap-2 text-base text-slate-500"
      aria-label="Breadcrumb"
    >
      <RouterLink
        class="font-semibold text-blue-700 transition hover:text-blue-800"
        to="/curriculums"
      >
        หลักสูตร
      </RouterLink>
      <span class="text-slate-300">›</span>
      <span class="max-w-[420px] truncate">
        {{ contextCurriculum?.curriculumNameTh || 'สาขาวิชา' }}
      </span>
      <span class="text-slate-300">›</span>
      <span class="font-semibold text-slate-700">วิชาเอก / สาขา</span>
    </nav>

    <!-- Header -->
    <header
      class="flex flex-col gap-4 border-b border-slate-200 pb-4 lg:flex-row lg:items-end lg:justify-between"
    >
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">การจัดการหลักสูตร</p>
        <h1 class="m-0 text-2xl font-semibold tracking-tight text-slate-900">
          วิชาเอก / สาขาในหลักสูตร
        </h1>
        <p class="mt-1 max-w-4xl text-base leading-6 text-slate-500">
          <template v-if="isContextual">
            {{ contextCurriculum?.curriculumNameTh || '-' }} · จัดการสาขา โครงสร้าง และอาจารย์ของหลักสูตรนี้
          </template>
          <template v-else>
            เลือกหลักสูตรเพื่อดูและจัดการวิชาเอก / สาขาที่อยู่ภายในหลักสูตร
          </template>
        </p>
      </div>

      <div class="flex shrink-0 flex-wrap gap-2">
        <button
          v-if="isContextual"
          class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:border-blue-300 hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50"
          type="button"
          @click="router.push('/curriculums')"
        >
          กลับไปหน้าหลักสูตร
        </button>

        <button
          v-if="canManage"
          class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-slate-200 disabled:text-slate-400 disabled:opacity-100"
          type="button"
          :disabled="!currentCurriculumId"
          @click="openCreate"
        >
          + เพิ่มวิชาเอก / สาขา
        </button>
      </div>
    </header>

    <!-- Compact curriculum summary -->
    <section
      v-if="isContextual && contextCurriculum"
      class="grid gap-3 md:grid-cols-3"
      aria-label="ข้อมูลสรุปหลักสูตร"
    >
      <div class="flex min-w-0 items-center gap-3 rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="shrink-0 text-base text-slate-500">หลักสูตร</span>
        <strong
          class="min-w-0 truncate text-base font-semibold text-slate-900"
          :title="contextCurriculum.curriculumNameTh"
        >
          {{ contextCurriculum.curriculumNameTh }}
        </strong>
      </div>

      <div class="flex items-center gap-3 rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="text-base text-slate-500">ปีหลักสูตร</span>
        <strong class="text-base font-semibold text-slate-900">
          {{ contextCurriculum.curriculumYear || '-' }}
        </strong>
      </div>

      <div class="flex items-center gap-3 rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm">
        <span class="text-base text-slate-500">จำนวนสาขา</span>
        <strong class="text-base font-semibold text-slate-900">
          {{ majors.length }} สาขา
        </strong>
      </div>
    </section>

    <!-- Filters -->
    <section
      class="grid gap-4 rounded-xl border border-blue-200 bg-blue-50/40 p-4 shadow-sm lg:grid-cols-12"
      aria-label="ค้นหาและกรองข้อมูล"
    >
      <label
        :class="[
          'grid gap-2 text-base font-medium text-slate-700',
          isContextual ? 'lg:col-span-12' : 'lg:col-span-7',
        ]"
      >
        <span>ค้นหา</span>
        <input
          v-model="search"
          class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          type="search"
          placeholder="ค้นหาชื่อวิชาเอก / สาขา"
        />
      </label>

      <label
        v-if="!isContextual"
        class="grid gap-2 text-base font-medium text-slate-700 lg:col-span-5"
      >
        <span>หลักสูตร</span>
        <select
          v-model.number="filterCurriculumId"
          class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          @change="loadMajors"
        >
          <option :value="null">-- เลือกหลักสูตร --</option>
          <option
            v-for="item in curriculums"
            :key="item.curriculumId"
            :value="item.curriculumId"
          >
            {{ item.curriculumNameTh }} ({{ item.curriculumYear }})
          </option>
        </select>
      </label>
    </section>

    <!-- Main content -->
    <section class="min-w-0 overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
      <div
        v-if="loading"
        class="px-6 py-14 text-center text-base text-slate-500"
      >
        กำลังโหลดข้อมูล...
      </div>

      <div
        v-else-if="!currentCurriculumId"
        class="px-6 py-14 text-center"
      >
        <p class="m-0 text-base font-semibold text-slate-800">กรุณาเลือกหลักสูตรก่อน</p>
        <p class="mt-1.5 text-base text-slate-500">
          ระบบจะแสดงวิชาเอก / สาขาที่เชื่อมกับหลักสูตรที่เลือก
        </p>
      </div>

      <div
        v-else-if="!majors.length"
        class="px-6 py-14 text-center"
      >
        <p class="m-0 text-base font-semibold text-slate-800">
          ยังไม่มีวิชาเอก / สาขาในหลักสูตรนี้
        </p>
        <p class="mt-1.5 text-base text-slate-500">
          เพิ่มสาขาโดยเลือกจากข้อมูลตั้งต้น วิชาเอก / สาขา
        </p>
        <button
          v-if="canManage"
          class="mt-5 inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700"
          type="button"
          @click="openCreate"
        >
          + เพิ่มวิชาเอก / สาขา
        </button>
      </div>

      <div v-else class="w-full overflow-x-auto">
        <table class="w-full min-w-[1040px] border-collapse">
          <thead>
            <tr>
              <th
                v-if="!isContextual"
                class="w-[18%] border-b border-slate-200 px-4 py-3 text-left text-base font-semibold text-slate-600"
              >
                หลักสูตร
              </th>
              <th class="w-[24%] border-b border-slate-200 px-4 py-3 text-left text-base font-semibold text-slate-600">
                วิชาเอก / สาขา
              </th>
              <th class="w-[22%] border-b border-slate-200 px-4 py-3 text-left text-base font-semibold text-slate-600">
                ชื่อภาษาอังกฤษ
              </th>
              <th class="w-[12%] border-b border-slate-200 px-4 py-3 text-center text-base font-semibold text-slate-600">
                หน่วยกิตขั้นต่ำ
              </th>
              <th class="w-[7%] border-b border-slate-200 px-4 py-3 text-center text-base font-semibold text-slate-600">
                ลำดับ
              </th>
              <th class="w-[9%] border-b border-slate-200 px-4 py-3 text-center text-base font-semibold text-slate-600">
                สถานะ
              </th>
              <th class="w-[300px] border-b border-slate-200 px-4 py-3 text-right text-base font-semibold text-slate-600">
                การจัดการ
              </th>
            </tr>
          </thead>

          <tbody>
            <tr
              v-for="item in majors"
              :key="item.majorId"
              class="transition hover:bg-slate-50/70"
            >
              <td
                v-if="!isContextual"
                class="border-b border-slate-200 px-4 py-3 align-middle text-base"
              >
                <div
                  class="max-w-[280px] truncate text-base text-slate-700"
                  :title="item.curriculumNameTh"
                >
                  {{ item.curriculumNameTh }}
                </div>
              </td>

              <td class="border-b border-slate-200 px-4 py-3 align-middle text-base">
                <div class="font-semibold text-slate-900">{{ item.majorNameTh }}</div>
                <div class="mt-0.5 text-sm font-medium text-blue-700">{{ item.majorCode }}</div>
              </td>

              <td class="border-b border-slate-200 px-4 py-3 align-middle text-base text-slate-600">
                {{ item.majorNameEn || '-' }}
              </td>

              <td class="border-b border-slate-200 px-4 py-3 text-center align-middle text-base font-medium text-slate-700">
                {{ item.minTotalCredits }}
              </td>

              <td class="border-b border-slate-200 px-4 py-3 text-center align-middle text-base text-slate-600">
                <select v-if="currentCurriculumId" :value="item.sortOrder" :disabled="reorderingId !== null" @change="reorder(item, Number(($event.target as HTMLSelectElement).value))">
                  <option v-for="order in majors.length" :key="order" :value="order">{{ order }}</option>
                </select>
                <span v-else>{{ item.sortOrder }}</span>
              </td>

              <td class="border-b border-slate-200 px-4 py-3 text-center align-middle text-base">
                <span
                  :class="[
                    'inline-flex items-center rounded-full px-3 py-1 text-base font-medium',
                    item.status === 'ACTIVE'
                      ? 'bg-emerald-50 text-emerald-700 ring-1 ring-inset ring-emerald-200'
                      : 'bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-200',
                  ]"
                >
                  {{ item.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
                </span>
              </td>

              <td class="border-b border-slate-200 px-4 py-3 align-middle text-base">
                <div class="flex flex-nowrap items-center justify-end gap-2">
                  <button
                    class="inline-flex min-h-10 items-center justify-center whitespace-nowrap rounded-xl bg-blue-600 px-3.5 text-base font-medium text-white transition hover:bg-blue-700"
                    type="button"
                    @click="manageGroups(item.majorId)"
                  >
                    จัดการโครงสร้าง
                  </button>

                  <button
                    class="inline-flex min-h-10 items-center justify-center whitespace-nowrap rounded-xl border border-blue-200 bg-blue-50 px-3.5 text-base font-medium text-blue-700 transition hover:border-blue-300 hover:bg-blue-100"
                    type="button"
                    @click="manageLecturers(item.majorId)"
                  >
                    อาจารย์
                  </button>

                  <button
                    v-if="canManage"
                    class="inline-flex min-h-10 items-center justify-center whitespace-nowrap rounded-xl border border-blue-200 bg-white px-3.5 text-base font-medium text-blue-700 transition hover:bg-blue-50"
                    type="button"
                    @click="openEdit(item)"
                  >
                    แก้ไข
                  </button>

                  <button
                    v-if="canManage"
                    class="inline-flex min-h-10 items-center justify-center whitespace-nowrap rounded-xl border border-red-200 bg-red-50 px-3.5 text-base font-medium text-red-700 transition hover:bg-red-100"
                    type="button"
                    @click="remove(item)"
                  >
                    ลบ
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </section>
</template>
