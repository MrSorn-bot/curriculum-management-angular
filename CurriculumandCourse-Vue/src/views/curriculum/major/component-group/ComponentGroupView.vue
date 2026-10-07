<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter, RouterLink } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

import { curriculumService } from '@/services/curriculumService'
import { componentTypeService } from '@/services/componentTypeService'
import { majorService } from '@/services/majorService'
import { groupTypeService } from '@/services/groupTypeService'
import { componentGroupService } from '@/services/componentGroupService'
import { componentGroupCopyService } from '@/services/componentGroupCopyService'
import { useAutoFilter } from '@/composables/useAutoFilter'
import { useAppAlert } from '@/composables/useAppAlert'

import type { Curriculum } from '@/models/curriculum'
import type { Major } from '@/models/major'
import type { GroupType } from '@/models/group-type'
import type { ComponentType } from '@/models/component-type'
import type { ComponentGroup, CreateComponentGroupRequest } from '@/models/component-group'
import type { StructureCopyPreview } from '@/models/component-group-copy'

const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
const canManage = computed(() => authStore.isStaff)

const curriculums = ref<Curriculum[]>([])
const majors = ref<Major[]>([])
const formMajors = ref<Major[]>([])
const groupTypes = ref<GroupType[]>([])
const filterGroupTypes = ref<GroupType[]>([])
const componentTypes = ref<ComponentType[]>([])
const items = ref<ComponentGroup[]>([])

const loading = ref(false)
const saving = ref(false)
const reorderingId = ref<number | null>(null)
const errorMessage = ref('')
const successMessage = ref('')
const alert = useAppAlert()

watch(errorMessage, (message) => {
  if (message) alert.error(message)
})
watch(successMessage, (message) => {
  if (message) alert.success(message)
})
const isFormOpen = ref(false)
const isCopyModalOpen = ref(false)
const copyLoading = ref(false)
const copySaving = ref(false)
const copyPreview = ref<StructureCopyPreview | null>(null)
const copySourceMajorId = ref<number | null>(null)
const copyGroupTypeId = ref<number | null>(null)

const editingId = ref<number | null>(null)

const filterCurriculumId = ref<number | null>(null)
const filterMajorId = ref<number | null>(null)
const filterGroupTypeId = ref<number | null>(null)
const filterComponentTypeId = ref<number | null>(null)
const search = ref('')

const getDefaultMinCredits = (_group: GroupType) => {
  return 6
}

const sortBy = ref<'sortOrder' | 'groupTypeNameTh' | 'componentTypeNameTh' | 'minCredits'>('sortOrder')
const sortDirection = ref<'asc' | 'desc'>('asc')

const formCurriculumId = ref(0)

const form = reactive<CreateComponentGroupRequest>({
  majorId: 0,
  groupTypeId: 0,
  minCredits: 0,
})

const selectedComponentTypeId = ref<number | null>(null)
const editComponentTypeId = ref<number | null>(null)
const selectedGroupItems = ref<Record<number, number>>({})
const existingForFormMajor = ref<ComponentGroup[]>([])

const contextualMajorId = computed(() => {
  const value = Number(route.params.majorId)
  return Number.isInteger(value) && value > 0 ? value : null
})

const contextualComponentTypeId = computed(() => {
  const value = Number(route.params.componentTypeId)
  return Number.isInteger(value) && value > 0 ? value : null
})

const isContextual = computed(() => contextualMajorId.value !== null)
const isComponentTypeContext = computed(() => contextualComponentTypeId.value !== null)

const contextMajor = ref<Major | null>(null)
const contextComponentType = computed(() =>
  componentTypes.value.find((item) => item.componentTypeId === contextualComponentTypeId.value) ?? null,
)

let latestItemsRequestId = 0
let latestGroupTypesRequestId = 0

const filteredGroupTypes = computed(() => filterGroupTypes.value)

const createGroupTypesInSelectedComponent = computed(() => {
  if (!selectedComponentTypeId.value) return []
  return groupTypes.value.filter((item) => item.componentTypeId === selectedComponentTypeId.value)
})

const editGroupTypesInSelectedComponent = computed(() => {
  if (!editComponentTypeId.value) return []
  return groupTypes.value.filter((item) => item.componentTypeId === editComponentTypeId.value)
})

const selectedGroupCount = computed(() => Object.keys(selectedGroupItems.value).length)

const existingGroupTypeIds = computed(() => {
  return new Set(existingForFormMajor.value.map((item) => item.groupTypeId))
})

const canSubmitCreate = computed(() => {
  if (editingId.value) return true
  if (form.majorId <= 0) return false
  if (selectedGroupCount.value <= 0) return false

  return Object.values(selectedGroupItems.value).every((value) => {
    return Number.isFinite(Number(value)) && Number(value) >= 0
  })
})

const loadMasters = async () => {
  const [curriculumResponse, groupTypeResponse, componentTypeResponse] = await Promise.all([
    curriculumService.getAll({ pageIndex: 1, pageSize: 100 }),
    groupTypeService.getAll({ pageIndex: 1, pageSize: 100 }),
    componentTypeService.getAll({ pageIndex: 1, pageSize: 100 }),
  ])

  curriculums.value = curriculumResponse.data.data
  groupTypes.value = groupTypeResponse.data.data
  filterGroupTypes.value = groupTypeResponse.data.data
  componentTypes.value = componentTypeResponse.data.data
}

const loadMajors = async (
  curriculumId: number | null,
  target: typeof majors,
) => {
  target.value = curriculumId
    ? (
        await majorService.getAll({
          curriculumId,
          pageIndex: 1,
          pageSize: 100,
        })
      ).data.data
    : []
}

const loadItems = async () => {
  const requestId = ++latestItemsRequestId
  loading.value = true
  errorMessage.value = ''

  try {
    const response = await componentGroupService.getAll({
      curriculumId: isContextual.value ? null : filterCurriculumId.value,
      majorId: contextualMajorId.value ?? filterMajorId.value,
      componentTypeId: contextualComponentTypeId.value ?? filterComponentTypeId.value,
      groupTypeId: filterGroupTypeId.value,
      search: search.value || null,
      sortBy: sortBy.value,
      sortDirection: sortDirection.value,
      pageIndex: 1,
      pageSize: 100,
    })

    if (requestId === latestItemsRequestId) {
      items.value = response.data.data
    }
  } catch (error: any) {
    if (requestId === latestItemsRequestId) {
      errorMessage.value = error.response?.data?.message ?? 'โหลดข้อมูลกลุ่มวิชาไม่สำเร็จ'
    }
  } finally {
    if (requestId === latestItemsRequestId) {
      loading.value = false
    }
  }
}

const loadExistingForMajor = async (majorId: number) => {
  if (!majorId || majorId <= 0) {
    existingForFormMajor.value = []
    return
  }

  const response = await componentGroupService.getAll({
    majorId,
    pageIndex: 1,
    pageSize: 500,
  })

  existingForFormMajor.value = response.data.data
}

const onFilterCurriculum = async () => {
  filterMajorId.value = null
  await loadMajors(filterCurriculumId.value, majors)
  await loadItems()
}

const onFilterComponentType = async () => {
  filterGroupTypeId.value = null

  const requestId = ++latestGroupTypesRequestId
  const componentTypeId = filterComponentTypeId.value

  const [groupTypeResponse] = await Promise.all([
    groupTypeService.getAll({
      componentTypeId,
      pageIndex: 1,
      pageSize: 100,
    }),
    loadItems(),
  ])

  if (requestId === latestGroupTypesRequestId) {
    filterGroupTypes.value = groupTypeResponse.data.data
  }
}

const onFormCurriculum = async () => {
  form.majorId = 0
  formMajors.value = []
  existingForFormMajor.value = []
  selectedGroupItems.value = {}

  await loadMajors(formCurriculumId.value || null, formMajors)
}

const onFormMajorChange = async () => {
  selectedGroupItems.value = {}
  await loadExistingForMajor(form.majorId)
}

const groupLabel = (id: number) => {
  const group = groupTypes.value.find((item) => item.groupTypeId === id)
  return group ? `${group.componentTypeNameTh} / ${group.groupTypeNameTh}` : `ID: ${id}`
}

const clearCreateState = () => {
  selectedComponentTypeId.value = componentTypes.value[0]?.componentTypeId ?? null
  selectedGroupItems.value = {}
  existingForFormMajor.value = []
}

const openCreate = async () => {
  await router.push({
    path: '/component-groups/create',
    query: {
      majorId: contextualMajorId.value ?? filterMajorId.value ?? undefined,
      componentTypeId: contextualComponentTypeId.value ?? filterComponentTypeId.value ?? undefined,
    },
  })
  return

  editingId.value = null
  errorMessage.value = ''
  successMessage.value = ''

  clearCreateState()

  formCurriculumId.value = contextMajor.value?.curriculumId ?? 0
  formMajors.value = []

  Object.assign(form, {
    majorId: contextualMajorId.value ?? 0,
    groupTypeId: 0,
    minCredits: 0,
  })

  if (contextualMajorId.value) {
    await loadExistingForMajor(contextualMajorId.value!)
  }

  isFormOpen.value = true
}

const openCopy = async () => {
  if (!contextualMajorId.value) return
  copyLoading.value = true
  copyPreview.value = null
  copySourceMajorId.value = null
  copyGroupTypeId.value = null
  errorMessage.value = ''
  try {
    const response = await componentGroupCopyService.getPreview(contextualMajorId.value)
    copyPreview.value = response.data
    const firstSource = response.data.sources.find((source) =>
      source.groups.some((group) =>
        !contextualComponentTypeId.value || group.componentTypeId === contextualComponentTypeId.value,
      ),
    )
    copySourceMajorId.value = firstSource?.majorId ?? null
    isCopyModalOpen.value = true
    if (!firstSource) errorMessage.value = 'ไม่พบวิชาเอกต้นทางที่มีกลุ่มวิชาในหมวดนี้ที่อนุญาตให้คัดลอก'
  } catch (error: any) {
    errorMessage.value = error.response?.data?.message ?? 'ไม่สามารถโหลดข้อมูลสำหรับคัดลอกได้'
  } finally {
    copyLoading.value = false
  }
}

const availableCopySources = computed(() =>
  (copyPreview.value?.sources ?? []).filter((source) =>
    source.groups.some((group) =>
      !contextualComponentTypeId.value || group.componentTypeId === contextualComponentTypeId.value,
    ),
  ),
)

const selectedCopySource = computed(() =>
  availableCopySources.value.find((item) => item.majorId === copySourceMajorId.value) ?? null,
)

const selectedCopyGroups = computed(() =>
  (selectedCopySource.value?.groups ?? []).filter((group) =>
    !contextualComponentTypeId.value || group.componentTypeId === contextualComponentTypeId.value,
  ),
)

const selectedCopyCourseCount = computed(() =>
  selectedCopyGroups.value.reduce((sum, group) => sum + group.courseCount, 0),
)

watch(copySourceMajorId, () => { copyGroupTypeId.value = null })
const selectedCopyGroup = computed(() =>
  selectedCopyGroups.value.find((item) => item.groupTypeId === copyGroupTypeId.value) ?? null,
)

const confirmCopy = async () => {
  if (!contextualMajorId.value || !copySourceMajorId.value || !copyGroupTypeId.value) return
  copySaving.value = true
  try {
    const response = await componentGroupCopyService.copy(copySourceMajorId.value, contextualMajorId.value, copyGroupTypeId.value)
    successMessage.value = `คัดลอกกลุ่มวิชาสำเร็จ ${response.data.createdGroupCount} กลุ่ม และผูกรายวิชา ${response.data.createdCourseRelationCount} รายการ`
    isCopyModalOpen.value = false
    await loadItems()
  } catch (error: any) {
    errorMessage.value = error.response?.data?.message ?? 'คัดลอกกลุ่มวิชาไม่สำเร็จ'
  } finally {
    copySaving.value = false
  }
}

const openEdit = async (item: ComponentGroup) => {
  await router.push({
    path: `/component-groups/${item.componentGroupId}/edit`,
    query: { componentTypeId: contextualComponentTypeId.value ?? item.componentTypeId },
  })
  return

  editingId.value = item.componentGroupId
  errorMessage.value = ''
  successMessage.value = ''

  selectedGroupItems.value = {}

  formCurriculumId.value = item.curriculumId
  await loadMajors(item.curriculumId, formMajors)

  editComponentTypeId.value = item.componentTypeId

  Object.assign(form, {
    majorId: item.majorId,
    groupTypeId: item.groupTypeId,
    minCredits: item.minCredits,
  })

  await loadExistingForMajor(item.majorId)

  isFormOpen.value = true
}

const closeForm = () => {
  isFormOpen.value = false
  editingId.value = null
  errorMessage.value = ''
}

const isGroupSelected = (groupTypeId: number) => {
  return Object.prototype.hasOwnProperty.call(selectedGroupItems.value, groupTypeId)
}

const toggleGroup = (group: GroupType) => {
  const current = { ...selectedGroupItems.value }

  if (current[group.groupTypeId] !== undefined) {
    delete current[group.groupTypeId]
  } else {
    current[group.groupTypeId] = getDefaultMinCredits(group)
  }

  selectedGroupItems.value = current
}

const updateSelectedMinCredits = (groupTypeId: number, value: number) => {
  if (!isGroupSelected(groupTypeId)) return

  selectedGroupItems.value = {
    ...selectedGroupItems.value,
    [groupTypeId]: Number(value),
  }
}

const selectAllVisibleGroups = () => {
  const next = { ...selectedGroupItems.value }

  for (const group of createGroupTypesInSelectedComponent.value) {
    if (next[group.groupTypeId] === undefined) {
      next[group.groupTypeId] = getDefaultMinCredits(group)
    }
  }

  selectedGroupItems.value = next
}

const clearVisibleGroups = () => {
  const next = { ...selectedGroupItems.value }

  for (const group of createGroupTypesInSelectedComponent.value) {
    delete next[group.groupTypeId]
  }

  selectedGroupItems.value = next
}

const clearAllSelectedGroups = () => {
  selectedGroupItems.value = {}
}

const submitEdit = async () => {
  if (contextualMajorId.value !== null) {
    form.majorId = contextualMajorId.value
  }

  if (form.majorId <= 0 || form.groupTypeId <= 0) {
    errorMessage.value = 'กรุณาเลือกสาขาและกลุ่มวิชา'
    return
  }

  if (form.minCredits < 0) {
    errorMessage.value = 'หน่วยกิตขั้นต่ำต้องไม่น้อยกว่า 0'
    return
  }

  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    await componentGroupService.update(editingId.value as number, { ...form })
    isFormOpen.value = false
    await loadItems()
    successMessage.value = 'บันทึกข้อมูลสำเร็จ'
  } catch (error: any) {
    errorMessage.value = error.response?.data?.message ?? 'บันทึกข้อมูลไม่สำเร็จ'
  } finally {
    saving.value = false
  }
}

const submitCreateMany = async () => {
  if (contextualMajorId.value !== null) {
    form.majorId = contextualMajorId.value
  }

  if (form.majorId <= 0) {
    errorMessage.value = 'กรุณาเลือกสาขา'
    return
  }

  const selectedEntries = Object.entries(selectedGroupItems.value).map(([groupTypeId, minCredits]) => ({
    groupTypeId: Number(groupTypeId),
    minCredits: Number(minCredits),
  }))

  if (!selectedEntries.length) {
    errorMessage.value = 'กรุณาเลือกกลุ่มวิชาอย่างน้อย 1 กลุ่ม'
    return
  }

  if (selectedEntries.some((item) => !Number.isFinite(item.minCredits) || item.minCredits < 0)) {
    errorMessage.value = 'หน่วยกิตขั้นต่ำต้องเป็นตัวเลขและไม่น้อยกว่า 0'
    return
  }

  saving.value = true
  errorMessage.value = ''
  successMessage.value = ''

  let createdCount = 0
  let updatedCount = 0
  const errors: string[] = []

  try {
    await loadExistingForMajor(form.majorId)

    const existingMap = new Map<number, ComponentGroup>()

    for (const item of existingForFormMajor.value) {
      existingMap.set(item.groupTypeId, item)
    }

    for (const selected of selectedEntries) {
      const existing = existingMap.get(selected.groupTypeId)

      try {
        if (existing) {
          await componentGroupService.update(existing.componentGroupId, {
            majorId: existing.majorId,
            groupTypeId: existing.groupTypeId,
            minCredits: selected.minCredits,
          })

          updatedCount += 1
        } else {
          await componentGroupService.create({
            majorId: form.majorId,
            groupTypeId: selected.groupTypeId,
            minCredits: selected.minCredits,
          })

          createdCount += 1
        }
      } catch (error: any) {
        errors.push(error.response?.data?.message ?? `บันทึก ${groupLabel(selected.groupTypeId)} ไม่สำเร็จ`)
      }
    }

    await loadItems()
    await loadExistingForMajor(form.majorId)

    const messages = [
      `สร้างใหม่ ${createdCount} รายการ`,
      `อัปเดต ${updatedCount} รายการ`,
    ]

    if (errors.length) {
      errorMessage.value = `${messages.join(' / ')} | ข้อผิดพลาด: ${errors.join(', ')}`
      return
    }

    successMessage.value = messages.join(' / ')

    if (createdCount > 0 || updatedCount > 0) {
      isFormOpen.value = false
    }
  } finally {
    saving.value = false
  }
}

const submit = async () => {
  if (editingId.value) {
    await submitEdit()
  } else {
    await submitCreateMany()
  }
}

const remove = async (id: number) => {
  if (!confirm('ต้องการลบกลุ่มวิชานี้หรือไม่?')) return

  try {
    await componentGroupService.remove(id)
    await loadItems()
    successMessage.value = 'ลบข้อมูลสำเร็จ'
  } catch {
    errorMessage.value = 'ลบข้อมูลไม่สำเร็จ อาจมีรายวิชาใช้งานอยู่'
  }
}

const reorder = async (item: ComponentGroup, newOrder: number) => {
  if (newOrder === item.sortOrder || reorderingId.value !== null) return
  reorderingId.value = item.componentGroupId
  try {
    await componentGroupService.reorder(item.componentGroupId, newOrder)
    await loadItems()
  } catch (error: any) {
    errorMessage.value = error.response?.data?.message ?? 'จัดลำดับกลุ่มวิชาไม่สำเร็จ'
    await loadItems()
  } finally { reorderingId.value = null }
}

const manageCourses = (componentGroupId: number) => {
  router.push(`/component-groups/${componentGroupId}/courses`)
}

const clearFilters = async () => {
  search.value = ''
  filterComponentTypeId.value = contextualComponentTypeId.value
  filterGroupTypeId.value = null

  latestGroupTypesRequestId += 1
  filterGroupTypes.value = contextualComponentTypeId.value
    ? groupTypes.value.filter((item) => item.componentTypeId === contextualComponentTypeId.value)
    : groupTypes.value

  sortBy.value = 'sortOrder'
  sortDirection.value = 'asc'

  if (!isContextual.value) {
    filterCurriculumId.value = null
    filterMajorId.value = null
    majors.value = []
  }

  await loadItems()
}

useAutoFilter(search, loadItems)

onMounted(async () => {
  await loadMasters()

  if (contextualComponentTypeId.value !== null) {
    filterComponentTypeId.value = contextualComponentTypeId.value
    filterGroupTypes.value = groupTypes.value.filter(
      (item) => item.componentTypeId === contextualComponentTypeId.value,
    )
  }

  if (contextualMajorId.value !== null) {
    contextMajor.value = (await majorService.getById(contextualMajorId.value)).data
    filterMajorId.value = contextualMajorId.value
  }

  await loadItems()
})
</script>

<template>
  <section class="grid w-full min-w-0 gap-5 text-base text-slate-900">
    <nav v-if="isContextual && contextMajor" class="flex flex-wrap items-center gap-2 text-base text-slate-500">
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" to="/curriculums">หลักสูตร</RouterLink>
      <span class="text-slate-300">›</span>
      <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" :to="`/curriculums/${contextMajor.curriculumId}/majors`">วิชาเอก / สาขา</RouterLink>
      <template v-if="isComponentTypeContext">
        <span class="text-slate-300">›</span>
        <RouterLink class="font-semibold text-blue-700 transition hover:text-blue-800" :to="`/majors/${contextMajor.majorId}/component-types`">หมวดวิชา</RouterLink>
      </template>
      <span class="text-slate-300">›</span>
      <span class="font-semibold text-slate-700">{{ isComponentTypeContext ? contextComponentType?.componentTypeNameTh || 'กลุ่มวิชา' : 'กลุ่มวิชา' }}</span>
    </nav>

    <header class="flex flex-col gap-4 border-b border-slate-200 pb-5 lg:flex-row lg:items-end lg:justify-between">
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">โครงสร้างหลักสูตร</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight text-slate-900">
          <template v-if="isComponentTypeContext">กลุ่มวิชาใน{{ contextComponentType?.componentTypeNameTh || 'หมวดวิชา' }}</template>
          <template v-else-if="isContextual">กลุ่มวิชาในวิชาเอก / สาขา</template>
          <template v-else>กลุ่มวิชาในโครงสร้างหลักสูตร</template>
        </h1>
        <p class="mt-1.5 max-w-4xl text-base leading-6 text-slate-500">
          <template v-if="isContextual && contextMajor">
            {{ contextMajor.majorNameTh }}
            <template v-if="isComponentTypeContext && contextComponentType"> · แสดงเฉพาะกลุ่มในหมวด “{{ contextComponentType.componentTypeNameTh }}” เพื่อไม่ให้ข้อมูลปนกัน</template>
            <template v-else> · จัดการกลุ่มวิชาในโครงสร้างของสาขานี้</template>
          </template>
          <template v-else>ค้นหาและจัดการกลุ่มวิชาในโครงสร้างหลักสูตร</template>
        </p>
        <p v-if="contextComponentType?.isFreeElective" class="mt-2 rounded-xl bg-violet-50 px-4 py-3 text-base font-medium text-violet-700">
          หมวดวิชาเลือกเสรีไม่ต้องกำหนดรายวิชาล่วงหน้า
        </p>
      </div>

      <div class="flex shrink-0 flex-wrap gap-2">
        <button v-if="isContextual && contextMajor" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100" type="button" @click="router.push(isComponentTypeContext ? `/majors/${contextMajor.majorId}/component-types` : `/curriculums/${contextMajor.curriculumId}/majors`)">
          {{ isComponentTypeContext ? 'กลับไปหน้าหมวดวิชา' : 'กลับไปหน้าวิชาเอก / สาขา' }}
        </button>
        <button v-if="canManage && isContextual" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCopy">คัดลอกจากวิชาเอกอื่น</button>
        <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCreate">+ เพิ่มกลุ่มวิชา</button>
      </div>
    </header>

    <section v-if="isContextual && contextMajor" class="grid gap-3 sm:grid-cols-3">
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">วิชาเอก / สาขา</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ contextMajor.majorNameTh }}</strong></div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">หมวดวิชา</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ contextComponentType?.componentTypeNameTh || 'ทุกหมวด' }}</strong></div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">จำนวนกลุ่ม</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ items.length }} กลุ่ม</strong></div>
    </section>

    <section class="grid gap-4 rounded-xl border border-blue-200 bg-blue-50/40 p-4 shadow-sm lg:grid-cols-12">
      <label :class="['grid gap-1.5 text-base font-semibold text-slate-700', isContextual ? (isComponentTypeContext ? 'lg:col-span-6' : 'lg:col-span-4') : 'lg:col-span-3']">
        <span>ค้นหา</span>
        <input v-model.trim="search" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100" type="search" :placeholder="isComponentTypeContext ? 'ค้นหาชื่อกลุ่มวิชา' : 'ค้นหาหมวด / กลุ่มวิชา'" @keyup.enter="loadItems" />
      </label>

      <label v-if="!isContextual" class="grid gap-1.5 text-base font-semibold text-slate-700 lg:col-span-2">
        <span>หลักสูตร</span>
        <select v-model.number="filterCurriculumId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="onFilterCurriculum">
          <option :value="null">ทุกหลักสูตร</option>
          <option v-for="item in curriculums" :key="item.curriculumId" :value="item.curriculumId">{{ item.curriculumNameTh }}</option>
        </select>
      </label>

      <label v-if="!isContextual" class="grid gap-1.5 text-base font-semibold text-slate-700 lg:col-span-2">
        <span>วิชาเอก / สาขา</span>
        <select v-model.number="filterMajorId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="loadItems">
          <option :value="null">ทุกสาขา</option>
          <option v-for="item in majors" :key="item.majorId" :value="item.majorId">{{ item.majorNameTh }}</option>
        </select>
      </label>

      <label v-if="!isComponentTypeContext" :class="['grid gap-1.5 text-base font-semibold text-slate-700', isContextual ? 'lg:col-span-4' : 'lg:col-span-2']">
        <span>หมวดวิชา</span>
        <select v-model.number="filterComponentTypeId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="onFilterComponentType">
          <option :value="null">ทุกหมวดวิชา</option>
          <option v-for="item in componentTypes" :key="item.componentTypeId" :value="item.componentTypeId">{{ item.componentTypeNameTh }}</option>
        </select>
      </label>

      <label :class="['grid gap-1.5 text-base font-semibold text-slate-700', isContextual ? 'lg:col-span-3' : 'lg:col-span-2']">
        <span>กลุ่มวิชา</span>
        <select v-model.number="filterGroupTypeId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="loadItems">
          <option :value="null">ทุกกลุ่มวิชา</option>
          <option v-for="item in filteredGroupTypes" :key="item.groupTypeId" :value="item.groupTypeId">{{ item.groupTypeNameTh }}</option>
        </select>
      </label>

      <label :class="['grid gap-1.5 text-base font-semibold text-slate-700', isContextual ? 'lg:col-span-2' : 'lg:col-span-1']">
        <span>เรียงตาม</span>
        <select v-model="sortBy" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="loadItems">
          <option value="sortOrder">ลำดับ</option><option value="groupTypeNameTh">ชื่อกลุ่ม</option><option v-if="!isComponentTypeContext" value="componentTypeNameTh">ชื่อหมวด</option><option value="minCredits">หน่วยกิต</option>
        </select>
      </label>

      <label :class="['grid gap-1.5 text-base font-semibold text-slate-700', isContextual ? 'lg:col-span-1' : 'lg:col-span-1']">
        <span>ทิศทาง</span>
        <select v-model="sortDirection" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" @change="loadItems">
          <option value="asc">น้อย → มาก</option><option value="desc">มาก → น้อย</option>
        </select>
      </label>

      <div class="flex items-end lg:col-span-12 lg:justify-end"><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-white px-4 text-base font-medium text-blue-700 transition hover:bg-blue-50" type="button" @click="clearFilters">ล้างตัวกรอง</button></div>
    </section>

    <section class="min-w-0 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div v-if="loading" class="px-6 py-16 text-center text-base text-slate-500">กำลังโหลดข้อมูล...</div>
      <div v-else-if="!items.length" class="px-6 py-16 text-center">
        <p class="m-0 text-base font-semibold text-slate-800">ไม่พบกลุ่มวิชา</p>
        <p class="mt-1.5 text-base text-slate-500">{{ isComponentTypeContext ? 'หมวดนี้ยังไม่มีกลุ่มวิชา หรือไม่พบข้อมูลตามคำค้นหา' : 'ไม่พบข้อมูลตามเงื่อนไขที่ค้นหา' }}</p>
        <button v-if="canManage && isContextual" class="mt-5 inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700" type="button" @click="openCreate">+ เพิ่มกลุ่มวิชา</button>
      </div>
      <div v-else class="w-full overflow-x-auto">
        <table class="w-full min-w-[900px] border-collapse">
          <thead><tr>
            <th v-if="!isContextual" class="border-b border-slate-200 px-4 py-3.5 text-left text-base font-semibold text-slate-600">หลักสูตร</th>
            <th v-if="!isContextual" class="border-b border-slate-200 px-4 py-3.5 text-left text-base font-semibold text-slate-600">วิชาเอก / สาขา</th>
            <th v-if="!isComponentTypeContext" class="border-b border-slate-200 px-4 py-3.5 text-left text-base font-semibold text-slate-600">หมวดวิชา</th>
            <th class="border-b border-slate-200 px-4 py-3.5 text-left text-base font-semibold text-slate-600">กลุ่มวิชา</th>
            <th class="border-b border-slate-200 px-4 py-3.5 text-center text-base font-semibold text-slate-600">หน่วยกิตขั้นต่ำ</th>
            <th class="border-b border-slate-200 px-4 py-3.5 text-center text-base font-semibold text-slate-600">ลำดับ</th>
            <th class="border-b border-slate-200 px-4 py-3.5 text-right text-base font-semibold text-slate-600">จัดการ</th>
          </tr></thead>
          <tbody><tr v-for="item in items" :key="item.componentGroupId" class="border-t border-slate-100 transition hover:bg-blue-50/50">
            <td v-if="!isContextual" class="px-4 py-3.5 text-base text-slate-700">{{ item.curriculumNameTh }}</td>
            <td v-if="!isContextual" class="px-4 py-3.5 text-base text-slate-700">{{ item.majorNameTh }}</td>
            <td v-if="!isComponentTypeContext" class="px-4 py-3.5 text-base text-slate-700">{{ item.componentTypeNameTh }}</td>
            <td class="px-4 py-3.5 text-base font-semibold text-slate-900">{{ item.groupTypeNameTh }}</td>
            <td class="px-4 py-3.5 text-center text-base text-slate-700">{{ item.minCredits }}</td>
            <td class="px-4 py-3.5 text-center text-base text-slate-600">
              <select v-if="canManage && isContextual && isComponentTypeContext" :value="item.sortOrder" :disabled="reorderingId !== null" @change="reorder(item, Number(($event.target as HTMLSelectElement).value))">
                <option v-for="order in items.length" :key="order" :value="order">{{ order }}</option>
              </select>
              <span v-else>{{ item.sortOrder }}</span>
            </td>
            <td class="px-4 py-3.5"><div class="flex flex-nowrap items-center justify-end gap-2">
              <span v-if="item.isFreeElective" class="inline-flex min-h-11 items-center rounded-xl bg-violet-50 px-4 text-base font-medium text-violet-700">ไม่ต้องกำหนดรายวิชา</span>
              <button v-else class="inline-flex min-h-11 items-center justify-center whitespace-nowrap rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700" type="button" @click="manageCourses(item.componentGroupId)">จัดการรายวิชา</button>
              <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center whitespace-nowrap rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100" type="button" @click="openEdit(item)">แก้ไข</button>
              <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center whitespace-nowrap rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100" type="button" @click="remove(item.componentGroupId)">ลบ</button>
            </div></td>
          </tr></tbody>
        </table>
      </div>
    </section>

    <div v-if="isCopyModalOpen" class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="isCopyModalOpen = false">
      <section class="max-h-[90vh] w-full max-w-3xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl">
        <header class="flex items-start justify-between gap-4 border-b border-slate-100 px-6 py-5"><div><p class="mb-1 text-base font-semibold text-blue-700">คัดลอกโครงสร้าง</p><h2 class="m-0 text-xl font-bold text-slate-900">คัดลอกจากวิชาเอกอื่น</h2><p class="mt-1 text-base text-slate-500">{{ isComponentTypeContext ? `แสดงเฉพาะกลุ่มใน ${contextComponentType?.componentTypeNameTh || 'หมวดนี้'}` : 'เลือกวิชาเอกต้นทางแล้วตรวจสอบโครงสร้างก่อนยืนยัน' }}</p></div><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="copySaving" @click="isCopyModalOpen = false">ปิด</button></header>
        <div class="max-h-[calc(90vh-150px)] overflow-y-auto px-6 py-5">
          <div class="mb-5 rounded-xl border border-blue-200 bg-blue-50/60 p-4"><span class="text-base font-semibold text-blue-700">วิชาเอกปลายทาง</span><strong class="mt-1 block text-base font-semibold text-slate-900">{{ contextMajor?.majorNameTh || '-' }}</strong><span v-if="contextComponentType" class="mt-1 block text-base text-slate-500">หมวด: {{ contextComponentType.componentTypeNameTh }}</span></div>
          <label class="grid gap-1.5 text-base font-semibold text-slate-700"><span>คัดลอกจากวิชาเอก</span><select v-model.number="copySourceMajorId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" :disabled="copySaving || !availableCopySources.length"><option :value="null">-- เลือกวิชาเอกต้นทาง --</option><option v-for="source in availableCopySources" :key="source.majorId" :value="source.majorId">{{ source.majorNameTh }}</option></select></label>
          <label v-if="selectedCopySource" class="mt-4 grid gap-1.5 text-base font-semibold text-slate-700"><span>เลือกกลุ่มวิชาที่ต้องการคัดลอก</span><select v-model.number="copyGroupTypeId" class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition focus:border-blue-500 focus:ring-2 focus:ring-blue-100" :disabled="copySaving || !selectedCopyGroups.length"><option :value="null">-- เลือกกลุ่มวิชา --</option><option v-for="group in selectedCopyGroups" :key="group.componentGroupId" :value="group.groupTypeId">{{ group.groupTypeNameTh }} — {{ group.courseCount }} รายวิชา</option></select></label>
          <div v-if="selectedCopySource" class="mt-5 grid gap-4">
            <div class="grid gap-3 sm:grid-cols-2"><div class="rounded-xl border border-slate-200 bg-slate-50 p-4"><span class="text-base text-slate-500">กลุ่มที่คัดลอกได้ในหมวดนี้</span><strong class="mt-1 block text-xl text-slate-900">{{ selectedCopyGroups.length }}</strong></div><div class="rounded-xl border border-slate-200 bg-slate-50 p-4"><span class="text-base text-slate-500">รายวิชารวม</span><strong class="mt-1 block text-xl text-slate-900">{{ selectedCopyCourseCount }}</strong></div></div>
            <div class="overflow-hidden rounded-xl border border-slate-200"><ul class="divide-y divide-slate-200"><li v-for="group in selectedCopyGroups" :key="group.groupTypeId" class="flex flex-wrap items-center justify-between gap-2 px-4 py-3 text-base"><div><strong class="text-slate-900">{{ group.groupTypeNameTh }}</strong><span class="mt-1 block text-base text-slate-500">{{ group.courseCount }} รายวิชา · ขั้นต่ำ {{ group.minCredits }} หน่วยกิต</span></div><span v-if="group.isCore" class="rounded-full bg-blue-100 px-3 py-1 text-base font-semibold text-blue-700">กลุ่มวิชาแกน</span><span v-else-if="group.isCopyAllowed" class="rounded-full bg-blue-50 px-3 py-1 text-base font-semibold text-blue-700">คัดลอกได้</span></li></ul></div>
            <p class="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-base leading-6 text-amber-800">ระบบจะอ้างอิง Course เดิม ไม่สร้าง Course Master ซ้ำ และ Backend จะตรวจข้อมูลซ้ำก่อนบันทึก</p>
          </div>
          <div v-else class="mt-5 rounded-xl border border-dashed border-slate-300 bg-slate-50 px-5 py-10 text-center text-base text-slate-500">{{ availableCopySources.length ? 'เลือกวิชาเอกต้นทางเพื่อดูตัวอย่างข้อมูล' : 'ไม่พบวิชาเอกต้นทางที่สามารถคัดลอกกลุ่มในหมวดนี้ได้' }}</div>
        </div>
        <footer class="flex flex-wrap justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4"><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-white px-4 text-base font-medium text-blue-700 transition hover:bg-blue-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="copySaving" @click="isCopyModalOpen = false">ยกเลิก</button><button class="inline-flex min-h-11 min-w-36 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="copySaving || copyLoading || !selectedCopyGroup" @click="confirmCopy">{{ copySaving ? 'กำลังคัดลอก...' : 'คัดลอกกลุ่มวิชา' }}</button></footer>
      </section>
    </div>
  </section>
</template>
