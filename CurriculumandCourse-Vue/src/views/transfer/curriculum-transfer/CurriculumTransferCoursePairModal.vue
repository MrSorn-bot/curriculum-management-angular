<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { useAppConfirm } from '@/composables/useAppConfirm'
import { getApiErrorMessage } from '@/utils/apiError'
import { ArrowRight, GripVertical, Sparkles, Trash2 } from 'lucide-vue-next'
import type {
  CurriculumCourseOption,
  CurriculumTransfer,
  CurriculumTransferCoursePair,
} from '@/models/curriculum-transfer'

const props = defineProps<{
  transfer: CurriculumTransfer | null
  canManage: boolean
}>()

const emit = defineEmits<{
  close: []
  changed: [pairCount: number]
}>()

const { confirm } = useAppConfirm()

const pairs = ref<CurriculumTransferCoursePair[]>([])
const oldCourses = ref<CurriculumCourseOption[]>([])
const newCourses = ref<CurriculumCourseOption[]>([])
const oldSearch = ref('')
const newSearch = ref('')
const selectedOldId = ref<number | null>(null)
const selectedNewId = ref<number | null>(null)
const note = ref('')
const loading = ref(false)
const saving = ref(false)
const error = ref('')

const courseText = (code: string | null, nameTh: string) =>
  code ? `${code} ${nameTh}` : nameTh

const matches = (course: CurriculumCourseOption, keyword: string) => {
  const q = keyword.trim().toLowerCase()
  if (!q) return true
  return [course.courseCode, course.courseNameTh, course.courseNameEn]
    .some((value) => value?.toLowerCase().includes(q))
}

const filteredOld = computed(() => oldCourses.value.filter((c) => matches(c, oldSearch.value)))
const filteredNew = computed(() => newCourses.value.filter((c) => matches(c, newSearch.value)))

const pairedOldIds = computed(() => new Set(pairs.value.map((p) => p.oldCourseId)))
const pairedNewIds = computed(() => new Set(pairs.value.map((p) => p.newCourseId)))

const selectedOld = computed(() => oldCourses.value.find((c) => c.courseId === selectedOldId.value))
const selectedNew = computed(() => newCourses.value.find((c) => c.courseId === selectedNewId.value))

const isDuplicate = computed(() =>
  pairs.value.some(
    (p) => p.oldCourseId === selectedOldId.value && p.newCourseId === selectedNewId.value,
  ),
)

const canAdd = computed(
  () => !!selectedOld.value && !!selectedNew.value && !isDuplicate.value && !saving.value,
)

// ---- Auto-match: same course / same code / same Thai name ----

type MatchReason = 'SAME_COURSE' | 'SAME_CODE' | 'SAME_NAME'

interface MatchSuggestion {
  key: string
  oldCourse: CurriculumCourseOption
  newCourse: CurriculumCourseOption
  reason: MatchReason
}

const matchReasonLabel: Record<MatchReason, string> = {
  SAME_COURSE: 'วิชาเดียวกัน',
  SAME_CODE: 'รหัสวิชาตรงกัน',
  SAME_NAME: 'ชื่อวิชาตรงกัน',
}

const normalize = (value: string | null | undefined) =>
  (value ?? '').replace(/\s+/g, '').toLowerCase()

const suggestions = computed<MatchSuggestion[]>(() => {
  const result: MatchSuggestion[] = []

  for (const oldCourse of oldCourses.value) {
    // Old courses that already have a pair are left alone.
    if (pairedOldIds.value.has(oldCourse.courseId)) continue

    const code = normalize(oldCourse.courseCode)
    const name = normalize(oldCourse.courseNameTh)
    let match: { course: CurriculumCourseOption; reason: MatchReason } | null = null

    const sameCourse = newCourses.value.find((c) => c.courseId === oldCourse.courseId)
    if (sameCourse) match = { course: sameCourse, reason: 'SAME_COURSE' }

    if (!match && code) {
      const sameCode = newCourses.value.find((c) => normalize(c.courseCode) === code)
      if (sameCode) match = { course: sameCode, reason: 'SAME_CODE' }
    }

    if (!match && name) {
      const sameName = newCourses.value.find((c) => normalize(c.courseNameTh) === name)
      if (sameName) match = { course: sameName, reason: 'SAME_NAME' }
    }

    if (match) {
      result.push({
        key: `${oldCourse.courseId}-${match.course.courseId}`,
        oldCourse,
        newCourse: match.course,
        reason: match.reason,
      })
    }
  }

  return result
})

const autoOpen = ref(false)
const checkedKeys = ref<Set<string>>(new Set())

const openAutoMatch = () => {
  checkedKeys.value = new Set(suggestions.value.map((s) => s.key))
  autoOpen.value = true
}

const toggleSuggestion = (key: string) => {
  const next = new Set(checkedKeys.value)
  if (next.has(key)) next.delete(key)
  else next.add(key)
  checkedKeys.value = next
}

const allChecked = computed(
  () => suggestions.value.length > 0 && suggestions.value.every((s) => checkedKeys.value.has(s.key)),
)

const toggleAll = () => {
  checkedKeys.value = allChecked.value
    ? new Set()
    : new Set(suggestions.value.map((s) => s.key))
}

const addSuggestedPairs = async () => {
  if (!props.transfer) return
  const chosen = suggestions.value.filter((s) => checkedKeys.value.has(s.key))
  if (!chosen.length) return

  saving.value = true
  error.value = ''

  try {
    const response = await curriculumTransferService.addCoursePairs(
      props.transfer.curriculumTransferId,
      chosen.map((s) => ({
        oldCourseId: s.oldCourse.courseId,
        newCourseId: s.newCourse.courseId,
        note: `จับคู่อัตโนมัติ: ${matchReasonLabel[s.reason]}`,
      })),
    )
    pairs.value = response.data
    autoOpen.value = false
    emit('changed', pairs.value.length)
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'จับคู่รายวิชาอัตโนมัติไม่สำเร็จ')
  } finally {
    saving.value = false
  }
}

// ---- Drag a course onto a course on the other side to pair them ----

type Side = 'old' | 'new'
const dragging = ref<{ side: Side; courseId: number } | null>(null)
const dropTargetId = ref<number | null>(null)

const onDragStart = (event: DragEvent, side: Side, courseId: number) => {
  dragging.value = { side, courseId }
  event.dataTransfer?.setData('text/plain', String(courseId))
  if (event.dataTransfer) event.dataTransfer.effectAllowed = 'link'
}

const onDragEnd = () => {
  dragging.value = null
  dropTargetId.value = null
}

const canDropOn = (side: Side) => !!dragging.value && dragging.value.side !== side

const onDrop = async (side: Side, courseId: number) => {
  const source = dragging.value
  onDragEnd()
  if (!source || source.side === side) return

  selectedOldId.value = side === 'old' ? courseId : source.courseId
  selectedNewId.value = side === 'new' ? courseId : source.courseId
  if (!isDuplicate.value) await addPair()
}

const load = async (transfer: CurriculumTransfer) => {
  loading.value = true
  error.value = ''

  try {
    const [pairResponse, optionResponse] = await Promise.all([
      curriculumTransferService.getCoursePairs(transfer.curriculumTransferId),
      props.canManage
        ? curriculumTransferService.getCourseOptions(transfer.curriculumTransferId)
        : Promise.resolve(null),
    ])

    pairs.value = pairResponse.data
    oldCourses.value = optionResponse?.data.oldCourses ?? []
    newCourses.value = optionResponse?.data.newCourses ?? []
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'โหลดข้อมูลการจับคู่รายวิชาไม่สำเร็จ')
  } finally {
    loading.value = false
  }
}

watch(
  () => props.transfer,
  (transfer) => {
    pairs.value = []
    oldCourses.value = []
    newCourses.value = []
    oldSearch.value = ''
    newSearch.value = ''
    selectedOldId.value = null
    selectedNewId.value = null
    note.value = ''
    error.value = ''
    autoOpen.value = false
    if (transfer) load(transfer)
  },
  { immediate: true },
)

const addPair = async () => {
  if (!props.transfer || !selectedOldId.value || !selectedNewId.value) return

  saving.value = true
  error.value = ''

  try {
    const response = await curriculumTransferService.addCoursePair(
      props.transfer.curriculumTransferId,
      {
        oldCourseId: selectedOldId.value,
        newCourseId: selectedNewId.value,
        note: note.value.trim() || null,
      },
    )
    pairs.value = response.data
    selectedOldId.value = null
    selectedNewId.value = null
    note.value = ''
    emit('changed', pairs.value.length)
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'จับคู่รายวิชาไม่สำเร็จ')
  } finally {
    saving.value = false
  }
}

const removePair = async (pair: CurriculumTransferCoursePair) => {
  if (!props.transfer) return
  if (
    !(await confirm(
      `ต้องการลบคู่รายวิชา “${courseText(pair.oldCourseCode, pair.oldCourseNameTh)}” ↔ “${courseText(pair.newCourseCode, pair.newCourseNameTh)}” หรือไม่?`,
    ))
  )
    return

  error.value = ''

  try {
    await curriculumTransferService.removeCoursePair(
      props.transfer.curriculumTransferId,
      pair.curriculumTransferCourseId,
    )
    pairs.value = pairs.value.filter(
      (p) => p.curriculumTransferCourseId !== pair.curriculumTransferCourseId,
    )
    emit('changed', pairs.value.length)
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'ลบคู่รายวิชาไม่สำเร็จ')
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="transfer"
      class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/50 p-4"
      @mousedown.self="emit('close')"
    >
      <div class="grid max-h-[92vh] w-full max-w-6xl grid-rows-[auto_1fr_auto] gap-4 overflow-hidden rounded-2xl bg-white p-6 shadow-2xl">
        <div>
          <h2 class="m-0 text-2xl font-bold text-blue-950">เทียบรายวิชา</h2>
          <p class="mt-1 text-base text-slate-500">
            {{ transfer.oldCurriculumCode }} ({{ transfer.oldCurriculumYear }})
            <ArrowRight :size="14" class="inline align-[-2px]" />
            {{ transfer.newCurriculumCode }} ({{ transfer.newCurriculumYear }})
            <template v-if="canManage">
              · คลิกเลือกฝั่งละ 1 วิชาแล้วกด “จับคู่” หรือลากวิชาไปวางบนวิชาอีกฝั่ง
            </template>
          </p>
        </div>

        <div class="grid min-h-0 gap-4 overflow-y-auto pr-1">
          <p v-if="error" class="rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-red-700">
            {{ error }}
          </p>

          <p v-if="loading" class="rounded-lg bg-purple-50 px-4 py-6 text-center text-purple-700">
            กำลังโหลดข้อมูล...
          </p>

          <template v-else>
            <!-- Auto-match -->
            <div
              v-if="canManage"
              class="grid gap-3 rounded-xl border border-amber-200 bg-amber-50/60 p-3"
            >
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="min-w-0">
                  <strong class="text-slate-800">จับคู่วิชาที่เหมือนกันอัตโนมัติ</strong>
                  <p class="m-0 text-sm text-slate-500">
                    หาวิชาเดียวกัน / รหัสวิชาตรงกัน / ชื่อวิชาตรงกัน ระหว่างสองหลักสูตร (ข้ามวิชาเก่าที่จับคู่แล้ว)
                  </p>
                </div>
                <button
                  v-if="!autoOpen"
                  type="button"
                  class="inline-flex items-center gap-1.5 rounded-lg bg-amber-500 px-4 py-2 font-semibold text-white hover:bg-amber-600 disabled:cursor-not-allowed disabled:opacity-50"
                  :disabled="!suggestions.length || saving"
                  @click="openAutoMatch"
                >
                  <Sparkles :size="16" />
                  {{ suggestions.length ? `พบ ${suggestions.length} คู่ – ตรวจสอบ` : 'ไม่พบวิชาที่เหมือนกัน' }}
                </button>
                <button
                  v-else
                  type="button"
                  class="rounded-lg border border-slate-300 bg-white px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50"
                  @click="autoOpen = false"
                >
                  ซ่อน
                </button>
              </div>

              <template v-if="autoOpen">
                <div class="max-h-64 overflow-y-auto rounded-lg border border-amber-200 bg-white">
                  <table class="w-full border-collapse text-left text-sm">
                    <thead class="sticky top-0 bg-amber-50">
                      <tr>
                        <th class="w-10 px-3 py-2">
                          <input type="checkbox" :checked="allChecked" @change="toggleAll" />
                        </th>
                        <th class="px-3 py-2">หลักสูตรเก่า</th>
                        <th class="w-6 px-1 py-2"></th>
                        <th class="px-3 py-2">หลักสูตรใหม่</th>
                        <th class="px-3 py-2">เหตุผล</th>
                      </tr>
                    </thead>
                    <tbody>
                      <tr
                        v-for="s in suggestions"
                        :key="s.key"
                        class="cursor-pointer border-t border-slate-100 hover:bg-amber-50/50"
                        @click="toggleSuggestion(s.key)"
                      >
                        <td class="px-3 py-2">
                          <input type="checkbox" :checked="checkedKeys.has(s.key)" @click.stop="toggleSuggestion(s.key)" />
                        </td>
                        <td class="px-3 py-2">
                          <strong>{{ s.oldCourse.courseCode ?? '-' }}</strong> {{ s.oldCourse.courseNameTh }}
                        </td>
                        <td class="px-1 py-2 text-amber-600"><ArrowRight :size="14" /></td>
                        <td class="px-3 py-2">
                          <strong>{{ s.newCourse.courseCode ?? '-' }}</strong> {{ s.newCourse.courseNameTh }}
                        </td>
                        <td class="whitespace-nowrap px-3 py-2">
                          <span class="rounded bg-amber-100 px-1.5 py-0.5 text-xs font-semibold text-amber-800">
                            {{ matchReasonLabel[s.reason] }}
                          </span>
                        </td>
                      </tr>
                    </tbody>
                  </table>
                </div>
                <div class="flex justify-end">
                  <button
                    type="button"
                    class="rounded-lg bg-purple-600 px-4 py-2 font-semibold text-white hover:bg-purple-700 disabled:cursor-not-allowed disabled:opacity-50"
                    :disabled="!checkedKeys.size || saving"
                    @click="addSuggestedPairs"
                  >
                    {{ saving ? 'กำลังบันทึก...' : `จับคู่ที่เลือก (${checkedKeys.size})` }}
                  </button>
                </div>
              </template>
            </div>

            <!-- Course pickers -->
            <div v-if="canManage" class="grid gap-4 md:grid-cols-2">
              <div
                v-for="side in (['old', 'new'] as const)"
                :key="side"
                class="grid min-w-0 grid-rows-[auto_auto_1fr] gap-2 rounded-xl border border-purple-200 p-3"
              >
                <div class="flex items-center justify-between gap-2">
                  <strong class="text-slate-800">
                    {{ side === 'old' ? 'หลักสูตรเก่า' : 'หลักสูตรใหม่' }}
                    <span class="font-normal text-slate-500">
                      ({{ side === 'old' ? transfer.oldCurriculumCode : transfer.newCurriculumCode }})
                    </span>
                  </strong>
                  <span class="text-sm text-slate-500">
                    {{ (side === 'old' ? filteredOld : filteredNew).length }} วิชา
                  </span>
                </div>

                <input
                  v-if="side === 'old'"
                  v-model="oldSearch"
                  type="search"
                  placeholder="ค้นหารหัส / ชื่อวิชา"
                  class="rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                />
                <input
                  v-else
                  v-model="newSearch"
                  type="search"
                  placeholder="ค้นหารหัส / ชื่อวิชา"
                  class="rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                />

                <div class="h-64 overflow-y-auto rounded-lg border border-slate-200">
                  <p
                    v-if="!(side === 'old' ? filteredOld : filteredNew).length"
                    class="px-3 py-6 text-center text-sm text-slate-400"
                  >
                    ไม่พบรายวิชาในหลักสูตรนี้
                  </p>
                  <button
                    v-for="course in side === 'old' ? filteredOld : filteredNew"
                    :key="course.courseId"
                    type="button"
                    draggable="true"
                    class="flex w-full cursor-grab items-start justify-between gap-2 border-b border-slate-100 px-3 py-2 text-left last:border-b-0 hover:bg-purple-50 active:cursor-grabbing"
                    :class="[
                      (side === 'old' ? selectedOldId : selectedNewId) === course.courseId
                        ? 'bg-purple-100 ring-2 ring-inset ring-purple-500 hover:bg-purple-100'
                        : '',
                      canDropOn(side) && dropTargetId === course.courseId
                        ? 'bg-green-100 ring-2 ring-inset ring-green-500'
                        : '',
                    ]"
                    @click="side === 'old' ? (selectedOldId = course.courseId) : (selectedNewId = course.courseId)"
                    @dragstart="onDragStart($event, side, course.courseId)"
                    @dragend="onDragEnd"
                    @dragover="canDropOn(side) && ($event.preventDefault(), (dropTargetId = course.courseId))"
                    @dragleave="dropTargetId === course.courseId && (dropTargetId = null)"
                    @drop.prevent="onDrop(side, course.courseId)"
                  >
                    <GripVertical :size="14" class="mt-1 shrink-0 text-slate-300" />
                    <span class="min-w-0 flex-1">
                      <span class="font-semibold text-slate-800">{{ course.courseCode ?? '-' }}</span>
                      <span class="ml-1.5 text-slate-700">{{ course.courseNameTh }}</span>
                      <span v-if="course.courseNameEn" class="block truncate text-xs text-slate-500">
                        {{ course.courseNameEn }}
                      </span>
                    </span>
                    <span class="flex shrink-0 flex-col items-end gap-0.5 text-xs">
                      <span class="text-slate-500">{{ course.credit }} นก.</span>
                      <span
                        v-if="(side === 'old' ? pairedOldIds : pairedNewIds).has(course.courseId)"
                        class="rounded bg-green-100 px-1.5 py-0.5 font-semibold text-green-700"
                      >
                        จับคู่แล้ว
                      </span>
                    </span>
                  </button>
                </div>
              </div>
            </div>

            <!-- Selected pair -->
            <div
              v-if="canManage"
              class="grid gap-3 rounded-xl border border-dashed border-purple-300 bg-purple-50/50 p-3 md:grid-cols-[1fr_auto_1fr]"
            >
              <div class="min-w-0 rounded-lg bg-white px-3 py-2">
                <span class="text-xs text-slate-500">วิชาหลักสูตรเก่า</span>
                <p class="m-0 truncate font-semibold" :class="selectedOld ? 'text-slate-800' : 'text-slate-400'">
                  {{ selectedOld ? courseText(selectedOld.courseCode, selectedOld.courseNameTh) : 'ยังไม่ได้เลือก' }}
                </p>
              </div>
              <ArrowRight :size="20" class="self-center justify-self-center text-purple-600" />
              <div class="min-w-0 rounded-lg bg-white px-3 py-2">
                <span class="text-xs text-slate-500">วิชาหลักสูตรใหม่</span>
                <p class="m-0 truncate font-semibold" :class="selectedNew ? 'text-slate-800' : 'text-slate-400'">
                  {{ selectedNew ? courseText(selectedNew.courseCode, selectedNew.courseNameTh) : 'ยังไม่ได้เลือก' }}
                </p>
              </div>

              <div class="flex flex-wrap items-center gap-2 md:col-span-3">
                <input
                  v-model="note"
                  type="text"
                  maxlength="500"
                  placeholder="หมายเหตุ (ถ้ามี)"
                  class="min-w-0 flex-1 rounded-lg border border-slate-300 bg-white px-3 py-2 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                />
                <span v-if="isDuplicate" class="text-sm font-medium text-red-600">คู่รายวิชานี้จับคู่ไว้แล้ว</span>
                <button
                  type="button"
                  class="rounded-lg bg-purple-600 px-4 py-2 font-semibold text-white hover:bg-purple-700 disabled:cursor-not-allowed disabled:opacity-50"
                  :disabled="!canAdd"
                  @click="addPair"
                >
                  {{ saving ? 'กำลังบันทึก...' : 'จับคู่' }}
                </button>
              </div>
            </div>

            <!-- Existing pairs -->
            <div class="overflow-x-auto rounded-xl border border-purple-200">
              <table class="w-full min-w-[760px] border-collapse text-left">
                <thead>
                  <tr class="bg-purple-50 text-slate-700">
                    <th class="w-12 px-3 py-2.5 text-center">#</th>
                    <th class="px-3 py-2.5">รายวิชาหลักสูตรเก่า</th>
                    <th class="w-8 px-1 py-2.5"></th>
                    <th class="px-3 py-2.5">รายวิชาหลักสูตรใหม่</th>
                    <th class="px-3 py-2.5">หมายเหตุ</th>
                    <th v-if="canManage" class="w-16 px-3 py-2.5"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-if="!pairs.length">
                    <td :colspan="canManage ? 6 : 5" class="px-3 py-6 text-center text-slate-500">
                      ยังไม่มีการจับคู่รายวิชา
                    </td>
                  </tr>
                  <tr
                    v-for="(pair, index) in pairs"
                    :key="pair.curriculumTransferCourseId"
                    class="border-t border-slate-100 hover:bg-purple-50/40"
                  >
                    <td class="px-3 py-2.5 text-center text-slate-500">{{ index + 1 }}</td>
                    <td class="px-3 py-2.5">
                      <strong>{{ pair.oldCourseCode ?? '-' }}</strong>
                      {{ pair.oldCourseNameTh }}
                      <span class="text-sm text-slate-500">({{ pair.oldCourseCredit }} นก.)</span>
                    </td>
                    <td class="px-1 py-2.5 text-purple-600"><ArrowRight :size="16" /></td>
                    <td class="px-3 py-2.5">
                      <strong>{{ pair.newCourseCode ?? '-' }}</strong>
                      {{ pair.newCourseNameTh }}
                      <span class="text-sm text-slate-500">({{ pair.newCourseCredit }} นก.)</span>
                    </td>
                    <td class="px-3 py-2.5 text-sm text-slate-600">{{ pair.note || '-' }}</td>
                    <td v-if="canManage" class="px-3 py-2.5 text-right">
                      <button
                        type="button"
                        class="rounded p-1.5 text-red-600 hover:bg-red-50 hover:text-red-700"
                        title="ลบคู่รายวิชา"
                        @click="removePair(pair)"
                      >
                        <Trash2 :size="16" />
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </template>
        </div>

        <div class="flex justify-end">
          <button
            type="button"
            class="rounded-lg border border-slate-300 bg-white px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50"
            @click="emit('close')"
          >
            ปิด
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>
