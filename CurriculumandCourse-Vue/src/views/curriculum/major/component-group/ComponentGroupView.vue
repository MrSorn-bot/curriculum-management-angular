<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter, RouterLink } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

import { curriculumService } from '@/services/curriculumService'
import { componentTypeService } from '@/services/componentTypeService'
import { majorService } from '@/services/majorService'
import { groupTypeService } from '@/services/groupTypeService'
import { componentGroupService } from '@/services/componentGroupService'
import { useAutoFilter } from '@/composables/useAutoFilter'
import { useAppAlert } from '@/composables/useAppAlert'
import { useAppConfirm } from '@/composables/useAppConfirm'
import DocumentViewerModal, { type DocumentItem } from '@/components/DocumentViewerModal.vue'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import { FileText, Eye, Briefcase } from 'lucide-vue-next'

import type { Curriculum } from '@/models/curriculum'
import type { Major } from '@/models/major'
import type { GroupType } from '@/models/group-type'
import type { ComponentType } from '@/models/component-type'
import type { ComponentGroup, CreateComponentGroupRequest } from '@/models/component-group'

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
const { confirm } = useAppConfirm()

watch(errorMessage, (message) => {
  if (message) alert.error(message)
})
watch(successMessage, (message) => {
  if (message) alert.success(message)
})
const isFormOpen = ref(false)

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
const docModalOpen = ref(false)
const docModalTitle = ref('')
const docModalFiles = ref<DocumentItem[]>([])
const docModalInitialPath = ref<string | null>(null)

const contextMajorTqf2Files = computed(() => splitStoredFilePaths(contextMajor.value?.tqf2FilePaths))
const contextMajorCareerFiles = computed(() => splitStoredFilePaths(contextMajor.value?.careerFilePaths))
const contextMajorHasDocs = computed(
  () => contextMajorTqf2Files.value.length > 0 || contextMajorCareerFiles.value.length > 0,
)

const openContextMajorDocs = (category?: 'tqf2' | 'career') => {
  if (!contextMajor.value) return
  const docs: DocumentItem[] = []

  contextMajorTqf2Files.value.forEach((p) => {
    docs.push({
      filePath: p,
      fileName: storedFileName(p),
      category: 'tqf2',
      categoryLabel: 'มคอ.2',
      title: `มคอ.2 - สาขา ${contextMajor.value?.majorNameTh}`,
    })
  })

  contextMajorCareerFiles.value.forEach((p) => {
    docs.push({
      filePath: p,
      fileName: storedFileName(p),
      category: 'career',
      categoryLabel: 'แนวทางอาชีพ',
      title: `แนวทางอาชีพ - สาขา ${contextMajor.value?.majorNameTh}`,
    })
  })

  if (!docs.length) {
    alert.info('สาขาวิชานี้ยังไม่มีเอกสารแนบ')
    return
  }

  docModalTitle.value = `เอกสารแนบของสาขา: ${contextMajor.value.majorNameTh} (${contextMajor.value.majorCode})`
  docModalFiles.value = docs
  if (category === 'tqf2' && contextMajorTqf2Files.value.length) {
    docModalInitialPath.value = contextMajorTqf2Files.value[0] ?? null
  } else if (category === 'career' && contextMajorCareerFiles.value.length) {
    docModalInitialPath.value = contextMajorCareerFiles.value[0] ?? null
  } else {
    docModalInitialPath.value = null
  }
  docModalOpen.value = true
}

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
}

const openCopy = async () => {
  if (!contextualMajorId.value || !contextualComponentTypeId.value) return
  await router.push(
    `/majors/${contextualMajorId.value}/component-types/${contextualComponentTypeId.value}/groups/copy`,
  )
}

const openEdit = async (item: ComponentGroup) => {
  await router.push({
    path: `/component-groups/${item.componentGroupId}/edit`,
    query: { componentTypeId: contextualComponentTypeId.value ?? item.componentTypeId },
  })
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
  console.info('[ComponentGroup:list] Selection changed', {
    groupTypeId: group.groupTypeId,
    selectedGroupTypeIds: Object.keys(current).map(Number),
  })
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

    const newEntries: CreateComponentGroupRequest[] = []
    console.info('[ComponentGroup:list] Save selected groups', {
      majorId: form.majorId,
      groupTypeIds: selectedEntries.map((item) => item.groupTypeId),
      selectedGroupTypeIds: Object.keys(selectedGroupItems.value).map(Number),
    })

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
          newEntries.push({
            majorId: form.majorId,
            groupTypeId: selected.groupTypeId,
            minCredits: selected.minCredits,
          })
        }
      } catch (error: any) {
        console.error('[ComponentGroup] Update failed', {
          majorId: form.majorId,
          groupTypeId: selected.groupTypeId,
          componentGroupId: existing?.componentGroupId ?? null,
          status: error.response?.status ?? null,
          message: error.response?.data?.message ?? error.message ?? 'บันทึกไม่สำเร็จ',
        })
        errors.push(error.response?.data?.message ?? `บันทึก ${groupLabel(selected.groupTypeId)} ไม่สำเร็จ`)
      }
    }

    if (newEntries.length > 0) {
      for (const entry of newEntries) {
        try {
          await componentGroupService.create(entry)
          createdCount += 1
        } catch (error: any) {
          console.error('[ComponentGroup] Create failed', {
            majorId: entry.majorId,
            groupTypeId: entry.groupTypeId,
            status: error.response?.status ?? null,
            message: error.response?.data?.message ?? error.message ?? 'บันทึกไม่สำเร็จ',
          })
          errors.push(
            error.response?.data?.message ?? `บันทึก ${groupLabel(entry.groupTypeId)} ไม่สำเร็จ`,
          )
        }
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
  if (!(await confirm('ต้องการลบกลุ่มวิชานี้หรือไม่?'))) return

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
        <button
          v-if="isContextual && contextMajorHasDocs"
          type="button"
          class="inline-flex min-h-11 items-center justify-center gap-1.5 rounded-xl border border-slate-200 bg-white px-3.5 text-base font-medium text-slate-700 shadow-sm transition hover:border-blue-300 hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-blue-100"
          title="เปิดดูเอกสาร มคอ.2 และ แนวทางอาชีพ ที่แนบไว้ตอนเพิ่มสาขา"
          @click="openContextMajorDocs()"
        >
          <FileText class="h-4 w-4 text-blue-600" />
          <span>เอกสารแนบสาขา</span>
        </button>
        <button v-if="isContextual && contextMajor" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100" type="button" @click="router.push(isComponentTypeContext ? `/majors/${contextMajor.majorId}/component-types` : `/curriculums/${contextMajor.curriculumId}/majors`)">
          {{ isComponentTypeContext ? 'กลับไปหน้าหมวดวิชา' : 'กลับไปหน้าวิชาเอก / สาขา' }}
        </button>
        <button v-if="canManage && isContextual && isComponentTypeContext" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-blue-200 bg-blue-50 px-4 text-base font-medium text-blue-700 transition hover:bg-blue-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCopy">คัดลอกจากวิชาเอกอื่น</button>
        <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCreate">+ เพิ่มกลุ่มวิชา</button>
      </div>
    </header>

    <section v-if="isContextual && contextMajor" class="grid gap-3 sm:grid-cols-3">
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">วิชาเอก / สาขา</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ contextMajor.majorNameTh }}</strong></div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">หมวดวิชา</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ contextComponentType?.componentTypeNameTh || 'ทุกหมวด' }}</strong></div>
      <div class="rounded-xl border border-slate-200 bg-white px-4 py-3 shadow-sm"><span class="text-base text-slate-500">จำนวนกลุ่ม</span><strong class="ml-2 text-base font-semibold text-slate-900">{{ items.length }} กลุ่ม</strong></div>

      <!-- เอกสารแนบของวิชาเอก (มคอ.2 / แนวทางอาชีพ) -->
      <div
        v-if="contextMajorHasDocs"
        class="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-blue-200 bg-blue-50/60 px-4 py-3 shadow-sm sm:col-span-3"
      >
        <div class="flex items-center gap-2">
          <FileText class="h-4 w-4 text-blue-700 shrink-0" />
          <span class="text-sm font-semibold text-blue-900">เอกสารที่แนบไว้ตอนเพิ่มวิชาเอก:</span>
        </div>
        <div class="flex flex-wrap items-center gap-2">
          <button
            v-if="contextMajorTqf2Files.length"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-lg border border-amber-300 bg-white px-3 py-1.5 text-xs font-semibold text-amber-800 shadow-xs hover:bg-amber-50 transition"
            @click="openContextMajorDocs('tqf2')"
          >
            <Eye class="h-3.5 w-3.5" />
            <span>มคอ.2 ({{ contextMajorTqf2Files.length }} ไฟล์)</span>
          </button>
          <button
            v-if="contextMajorCareerFiles.length"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-lg border border-blue-300 bg-white px-3 py-1.5 text-xs font-semibold text-blue-800 shadow-xs hover:bg-blue-50 transition"
            @click="openContextMajorDocs('career')"
          >
            <Briefcase class="h-3.5 w-3.5" />
            <span>แนวทางอาชีพ ({{ contextMajorCareerFiles.length }} ไฟล์)</span>
          </button>
        </div>
      </div>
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

    <!-- Document Viewer Modal -->
    <DocumentViewerModal
      v-model="docModalOpen"
      :title="docModalTitle"
      :documents="docModalFiles"
      :initial-file-path="docModalInitialPath"
    />
  </section>
</template>