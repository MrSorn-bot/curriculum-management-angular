<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { majorService } from '@/services/majorService'
import { componentTypeService } from '@/services/componentTypeService'
import { componentGroupCopyService } from '@/services/componentGroupCopyService'
import { useAppAlert } from '@/composables/useAppAlert'

import type { Major } from '@/models/major'
import type { ComponentType } from '@/models/component-type'
import type { CopyCandidate, CopyCourse, StructureCopyPreview } from '@/models/component-group-copy'

type CourseStatus = 'new' | 'existing' | 'repeat'

interface CourseRow extends CopyCourse {
  status: CourseStatus
  /** ชื่อกลุ่มที่ทำให้รายวิชานี้ถูกข้าม */
  conflictGroupName: string | null
}

interface GroupPlan {
  group: CopyCandidate
  rows: CourseRow[]
}

const route = useRoute()
const router = useRouter()
const alert = useAppAlert()

const majorId = computed(() => Number(route.params.majorId))
const componentTypeId = computed(() => {
  const value = Number(route.params.componentTypeId)
  return Number.isInteger(value) && value > 0 ? value : null
})

const loading = ref(true)
const saving = ref(false)
const major = ref<Major | null>(null)
const componentType = ref<ComponentType | null>(null)
const preview = ref<StructureCopyPreview | null>(null)
const sourceMajorId = ref<number | null>(null)
/** 0 = ทุกกลุ่มในหมวดนี้ */
const groupTypeId = ref<number | null>(null)

const backPath = computed(() =>
  componentTypeId.value
    ? `/majors/${majorId.value}/component-types/${componentTypeId.value}/groups`
    : `/majors/${majorId.value}/component-types`,
)

const inScope = (group: CopyCandidate) =>
  !componentTypeId.value || group.componentTypeId === componentTypeId.value

const sources = computed(() =>
  (preview.value?.sources ?? [])
    .map((source) => ({ ...source, groups: source.groups.filter(inScope) }))
    .filter((source) => source.groups.length > 0),
)

const selectedSource = computed(() => sources.value.find((item) => item.majorId === sourceMajorId.value) ?? null)
const sourceGroups = computed(() => selectedSource.value?.groups ?? [])

const selectedGroups = computed(() => {
  if (groupTypeId.value === 0) return sourceGroups.value
  return sourceGroups.value.filter((group) => group.groupTypeId === groupTypeId.value)
})

/**
 * แผนการคัดลอกแบบเดียวกับฝั่ง backend: วิชาในเอกเดียวกันห้ามซ้ำ
 * - existing: มีอยู่แล้วในวิชาเอกปลายทาง (กลุ่มใดก็ได้)
 * - repeat: ซ้ำกับกลุ่มต้นทางก่อนหน้าที่คัดลอกในรอบเดียวกัน
 */
const plan = computed<GroupPlan[]>(() => {
  const firstSeenIn = new Map<number, string>()
  return selectedGroups.value.map((group) => ({
    group,
    rows: (group.courses ?? []).map((course) => {
      if (course.existingGroupTypeNameTh) {
        return { ...course, status: 'existing', conflictGroupName: course.existingGroupTypeNameTh }
      }
      const seenIn = firstSeenIn.get(course.courseId)
      if (seenIn) return { ...course, status: 'repeat', conflictGroupName: seenIn }
      firstSeenIn.set(course.courseId, group.groupTypeNameTh)
      return { ...course, status: 'new', conflictGroupName: null }
    }),
  }))
})

const totals = computed(() => {
  const rows = plan.value.flatMap((item) => item.rows)
  return {
    newGroups: selectedGroups.value.filter((group) => !group.alreadyExistsInTarget).length,
    newCourses: rows.filter((row) => row.status === 'new').length,
    skipped: rows.filter((row) => row.status !== 'new').length,
  }
})

const canConfirm = computed(() => !saving.value && selectedGroups.value.length > 0 && groupTypeId.value !== null)

const selectSource = (id: number) => {
  if (saving.value) return
  sourceMajorId.value = id
}

watch(sourceGroups, (groups) => {
  if (groups.length === 1) groupTypeId.value = groups[0]?.groupTypeId ?? null
  else groupTypeId.value = groups.length ? 0 : null
})

const load = async () => {
  loading.value = true
  try {
    const [majorResponse, previewResponse, componentTypeResponse] = await Promise.all([
      majorService.getById(majorId.value),
      componentGroupCopyService.getPreview(majorId.value),
      componentTypeId.value ? componentTypeService.getById(componentTypeId.value) : Promise.resolve(null),
    ])
    major.value = majorResponse.data
    preview.value = previewResponse.data
    componentType.value = componentTypeResponse?.data ?? null
    sourceMajorId.value = sources.value[0]?.majorId ?? null
  } catch (error: any) {
    alert.error(error.response?.data?.message ?? 'ไม่สามารถโหลดข้อมูลสำหรับคัดลอกได้')
  } finally {
    loading.value = false
  }
}

const confirmCopy = async () => {
  if (!canConfirm.value || !sourceMajorId.value || groupTypeId.value === null) return
  saving.value = true
  try {
    const response = await componentGroupCopyService.copy(
      sourceMajorId.value,
      majorId.value,
      groupTypeId.value,
      componentTypeId.value,
    )
    alert.success(response.data.message || 'คัดลอกกลุ่มวิชาสำเร็จ')
    await router.push(backPath.value)
  } catch (error: any) {
    alert.error(error.response?.data?.message ?? 'คัดลอกกลุ่มวิชาไม่สำเร็จ')
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <section class="grid w-full min-w-0 gap-5 text-base text-slate-900">
    <nav v-if="major" class="flex flex-wrap items-center gap-2 text-base text-slate-500">
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" to="/curriculums">หลักสูตร</RouterLink>
      <span class="text-slate-300">›</span>
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" :to="`/curriculums/${major.curriculumId}/majors`">วิชาเอก / สาขา</RouterLink>
      <span class="text-slate-300">›</span>
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" :to="backPath">{{ componentType?.componentTypeNameTh || 'กลุ่มวิชา' }}</RouterLink>
      <span class="text-slate-300">›</span>
      <span class="font-semibold text-slate-700">คัดลอกจากวิชาเอกอื่น</span>
    </nav>

    <header class="flex flex-col gap-4 border-b border-slate-200 pb-5 lg:flex-row lg:items-end lg:justify-between">
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">คัดลอกโครงสร้าง</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight text-slate-900">คัดลอกกลุ่มวิชาจากวิชาเอกอื่น</h1>
        <p class="mt-1.5 max-w-4xl text-base leading-6 text-slate-500">
          ปลายทาง: <strong class="font-semibold text-slate-800">{{ major?.majorNameTh || '-' }}</strong>
          <template v-if="componentType"> · หมวด {{ componentType.componentTypeNameTh }}</template>
          · รายวิชาที่มีอยู่แล้วในวิชาเอกนี้จะไม่ถูกเพิ่มซ้ำ
        </p>
      </div>
      <button
        class="inline-flex min-h-11 shrink-0 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50"
        type="button"
        :disabled="saving"
        @click="router.push(backPath)"
      >
        กลับไปหน้ากลุ่มวิชา
      </button>
    </header>

    <div v-if="loading" class="rounded-2xl border border-slate-200 bg-white px-6 py-16 text-center text-base text-slate-500 shadow-sm">
      กำลังโหลดข้อมูล...
    </div>

    <div v-else-if="!sources.length" class="rounded-2xl border border-dashed border-slate-300 bg-slate-50 px-6 py-16 text-center">
      <p class="m-0 text-base font-semibold text-slate-800">ไม่พบวิชาเอกต้นทางที่คัดลอกได้</p>
      <p class="mt-1.5 text-base text-slate-500">ยังไม่มีวิชาเอกอื่นในหลักสูตรนี้ที่มีกลุ่มวิชาในหมวดนี้ซึ่งอนุญาตให้คัดลอก</p>
    </div>

    <div v-else class="grid min-w-0 gap-5 lg:grid-cols-12">
      <!-- ซ้าย: เลือกต้นทางและกลุ่ม -->
      <aside class="grid min-w-0 content-start gap-5 lg:col-span-4">
        <section class="rounded-2xl border border-slate-200 bg-white shadow-sm">
          <h2 class="m-0 border-b border-slate-100 px-5 py-4 text-lg font-bold text-slate-900">1. เลือกวิชาเอกต้นทาง</h2>
          <ul class="m-0 grid max-h-80 list-none gap-2 overflow-y-auto p-3">
            <li v-for="source in sources" :key="source.majorId">
              <button
                type="button"
                :class="[
                  'flex w-full items-center justify-between gap-3 rounded-xl border px-4 py-3 text-left transition',
                  sourceMajorId === source.majorId
                    ? 'border-blue-500 bg-blue-50 ring-2 ring-blue-100'
                    : 'border-slate-200 bg-white hover:border-blue-300 hover:bg-slate-50',
                ]"
                :disabled="saving"
                @click="selectSource(source.majorId)"
              >
                <span class="min-w-0 font-semibold text-slate-900">{{ source.majorNameTh }}</span>
                <span class="shrink-0 text-sm text-slate-500">{{ source.groups.length }} กลุ่ม</span>
              </button>
            </li>
          </ul>
        </section>

        <section v-if="selectedSource" class="rounded-2xl border border-slate-200 bg-white shadow-sm">
          <h2 class="m-0 border-b border-slate-100 px-5 py-4 text-lg font-bold text-slate-900">2. เลือกกลุ่มวิชา</h2>
          <div class="grid gap-2 p-3">
            <label
              v-if="sourceGroups.length > 1"
              :class="[
                'flex cursor-pointer items-center gap-3 rounded-xl border px-4 py-3 transition',
                groupTypeId === 0 ? 'border-blue-500 bg-blue-50 ring-2 ring-blue-100' : 'border-slate-200 hover:bg-slate-50',
              ]"
            >
              <input v-model.number="groupTypeId" type="radio" :value="0" class="h-4 w-4" :disabled="saving" />
              <span class="font-semibold text-slate-900">ทุกกลุ่มในหมวดนี้ ({{ sourceGroups.length }} กลุ่ม)</span>
            </label>
            <label
              v-for="group in sourceGroups"
              :key="group.groupTypeId"
              :class="[
                'flex cursor-pointer items-start gap-3 rounded-xl border px-4 py-3 transition',
                groupTypeId === group.groupTypeId ? 'border-blue-500 bg-blue-50 ring-2 ring-blue-100' : 'border-slate-200 hover:bg-slate-50',
              ]"
            >
              <input v-model.number="groupTypeId" type="radio" :value="group.groupTypeId" class="mt-1 h-4 w-4" :disabled="saving" />
              <span class="grid min-w-0 gap-0.5">
                <span class="font-semibold text-slate-900">{{ group.groupTypeNameTh }}</span>
                <span class="text-sm text-slate-500">
                  {{ group.courseCount }} รายวิชา · ขั้นต่ำ {{ group.minCredits }} หน่วยกิต
                </span>
                <span class="mt-1 flex flex-wrap gap-1.5">
                  <span v-if="group.isCore" class="rounded-full bg-blue-100 px-2.5 py-0.5 text-xs font-semibold text-blue-700">กลุ่มวิชาแกน</span>
                  <span v-if="group.alreadyExistsInTarget" class="rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-700">ปลายทางมีกลุ่มนี้แล้ว</span>
                  <span v-if="group.duplicateCourseCount" class="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-semibold text-slate-600">ซ้ำ {{ group.duplicateCourseCount }} วิชา</span>
                </span>
              </span>
            </label>
          </div>
        </section>
      </aside>

      <!-- ขวา: ตรวจสอบก่อนยืนยัน -->
      <section class="grid min-w-0 content-start gap-5 lg:col-span-8">
        <div class="grid gap-3 sm:grid-cols-3">
          <div class="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <span class="text-base text-slate-500">กลุ่มที่จะสร้างใหม่</span>
            <strong class="mt-1 block text-2xl text-slate-900">{{ totals.newGroups }} <span class="text-base font-medium text-slate-500">กลุ่ม</span></strong>
          </div>
          <div class="rounded-xl border border-emerald-200 bg-emerald-50/60 p-4 shadow-sm">
            <span class="text-base text-emerald-700">รายวิชาที่จะเพิ่ม</span>
            <strong class="mt-1 block text-2xl text-emerald-800">{{ totals.newCourses }} <span class="text-base font-medium">วิชา</span></strong>
          </div>
          <div class="rounded-xl border border-amber-200 bg-amber-50/60 p-4 shadow-sm">
            <span class="text-base text-amber-700">ข้าม (ซ้ำในวิชาเอก)</span>
            <strong class="mt-1 block text-2xl text-amber-800">{{ totals.skipped }} <span class="text-base font-medium">วิชา</span></strong>
          </div>
        </div>

        <div v-if="!plan.length" class="rounded-2xl border border-dashed border-slate-300 bg-slate-50 px-6 py-16 text-center text-base text-slate-500">
          เลือกกลุ่มวิชาทางด้านซ้ายเพื่อดูรายวิชาที่จะคัดลอก
        </div>

        <article v-for="item in plan" :key="item.group.groupTypeId" class="min-w-0 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <header class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 bg-slate-50 px-5 py-3">
            <h3 class="m-0 text-base font-bold text-slate-900">{{ item.group.groupTypeNameTh }}</h3>
            <span class="text-sm text-slate-500">
              {{ item.group.alreadyExistsInTarget ? 'เพิ่มรายวิชาเข้ากลุ่มเดิม' : 'สร้างกลุ่มใหม่' }} · ขั้นต่ำ {{ item.group.minCredits }} หน่วยกิต
            </span>
          </header>
          <p v-if="!item.rows.length" class="m-0 px-5 py-6 text-center text-base text-slate-500">กลุ่มนี้ไม่มีรายวิชา (คัดลอกเฉพาะโครงสร้างกลุ่ม)</p>
          <div v-else class="w-full overflow-x-auto">
            <table class="w-full min-w-[640px] border-collapse">
              <thead>
                <tr>
                  <th class="w-36 border-b border-slate-200 px-5 py-3 text-left text-sm font-semibold text-slate-600">รหัสวิชา</th>
                  <th class="border-b border-slate-200 px-5 py-3 text-left text-sm font-semibold text-slate-600">ชื่อวิชา</th>
                  <th class="w-24 border-b border-slate-200 px-5 py-3 text-center text-sm font-semibold text-slate-600">หน่วยกิต</th>
                  <th class="w-64 border-b border-slate-200 px-5 py-3 text-left text-sm font-semibold text-slate-600">ผลการคัดลอก</th>
                </tr>
              </thead>
              <tbody>
                <tr
                  v-for="row in item.rows"
                  :key="row.courseId"
                  :class="['border-t border-slate-100', row.status === 'new' ? '' : 'bg-slate-50/70 text-slate-500']"
                >
                  <td class="px-5 py-3 font-mono text-sm">{{ row.courseCode || '-' }}</td>
                  <td class="px-5 py-3 text-base">{{ row.courseNameTh }}</td>
                  <td class="px-5 py-3 text-center text-base">{{ row.credit }}</td>
                  <td class="px-5 py-3 text-sm">
                    <span v-if="row.status === 'new'" class="rounded-full bg-emerald-50 px-2.5 py-1 font-semibold text-emerald-700">เพิ่มเข้ากลุ่ม</span>
                    <span v-else-if="row.status === 'existing'" class="rounded-full bg-amber-50 px-2.5 py-1 font-semibold text-amber-700">ข้าม · มีแล้วใน “{{ row.conflictGroupName }}”</span>
                    <span v-else class="rounded-full bg-slate-100 px-2.5 py-1 font-semibold text-slate-600">ข้าม · ซ้ำกับ “{{ row.conflictGroupName }}”</span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </article>
      </section>

      <footer class="sticky bottom-0 z-10 flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-200 bg-white/95 px-5 py-4 shadow-lg backdrop-blur lg:col-span-12">
        <p class="m-0 text-base text-slate-600">
          <template v-if="selectedSource">
            จาก <strong class="text-slate-900">{{ selectedSource.majorNameTh }}</strong>
            → <strong class="text-slate-900">{{ major?.majorNameTh }}</strong>
            · เพิ่ม {{ totals.newCourses }} วิชา, ข้าม {{ totals.skipped }} วิชา
          </template>
          <template v-else>เลือกวิชาเอกต้นทาง</template>
        </p>
        <div class="flex flex-wrap gap-2">
          <button
            class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-white px-4 text-base font-medium text-blue-700 transition hover:bg-blue-50 disabled:cursor-not-allowed disabled:opacity-50"
            type="button"
            :disabled="saving"
            @click="router.push(backPath)"
          >
            ยกเลิก
          </button>
          <button
            class="inline-flex min-h-11 min-w-44 items-center justify-center rounded-xl bg-blue-600 px-5 text-base font-medium text-white shadow-sm transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
            type="button"
            :disabled="!canConfirm"
            @click="confirmCopy"
          >
            {{ saving ? 'กำลังคัดลอก...' : groupTypeId === 0 ? 'คัดลอกทุกกลุ่มในหมวดนี้' : 'คัดลอกกลุ่มวิชาที่เลือก' }}
          </button>
        </div>
      </footer>
    </div>
  </section>
</template>
