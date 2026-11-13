<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'

import { componentTypeService } from '@/services/componentTypeService'
import { groupTypeService } from '@/services/groupTypeService'
import { useAppAlert } from '@/composables/useAppAlert'
import { useAppConfirm } from '@/composables/useAppConfirm'
import { useAutoFilter } from '@/composables/useAutoFilter'
import { getApiErrorMessage } from '@/utils/apiError'

import type { ComponentType } from '@/models/component-type'
import type {
  GroupType,
  CreateGroupTypeRequest,
  UpdateGroupTypeRequest,
} from '@/models/group-type'

const componentTypes = ref<ComponentType[]>([])
const groupTypes = ref<GroupType[]>([])

const loading = ref(false)
const saving = ref(false)
const errorMessage = ref('')
const alert = useAppAlert()
const { confirm } = useAppConfirm()
watch(errorMessage, (message) => { if (message) alert.error(message) })

const isFormOpen = ref(false)
const editingId = ref<number | null>(null)
const selectedOrder = ref(1)

const search = ref('')
const filterComponentTypeId = ref<number | null>(null)
const route = useRoute()
const router = useRouter()
const contextualComponentTypeId = computed(() => {
  const value = Number(route.params.componentTypeId)
  return Number.isInteger(value) && value > 0 ? value : null
})
const isContextual = computed(() => contextualComponentTypeId.value !== null)
const contextComponentType = computed(() =>
  componentTypes.value.find(
    (item) => item.componentTypeId === contextualComponentTypeId.value,
  ),
)

const form = reactive<CreateGroupTypeRequest>({
  componentTypeId: 0,
  groupTypeNameTh: '',
  isCopyAllowed: false,
  isCore: false,
})



const loadComponentTypes = async () => {
  const response = await componentTypeService.getAll({
    pageIndex: 1,
    pageSize: 100,
  })

  componentTypes.value = response.data.data
}

const loadGroupTypes = async () => {
  loading.value = true
  errorMessage.value = ''

  try {
    const response = await groupTypeService.getAll({
      search: search.value || null,
      componentTypeId: contextualComponentTypeId.value ?? filterComponentTypeId.value,
      pageIndex: 1,
      pageSize: 100,
    })

    groupTypes.value = response.data.data
  } catch {
    errorMessage.value = 'โหลดข้อมูลประเภทกลุ่มวิชาไม่สำเร็จ'
  } finally {
    loading.value = false
  }
}

const resetForm = () => {
  editingId.value = null
  form.componentTypeId = contextualComponentTypeId.value ?? filterComponentTypeId.value ?? 0
  form.groupTypeNameTh = ''
  selectedOrder.value = 1
  form.isCopyAllowed = false
  form.isCore = false
}

const openCreateForm = () => {
  resetForm()
  isFormOpen.value = true
}

const openEditForm = (item: GroupType) => {
  editingId.value = item.groupTypeId

  form.componentTypeId = item.componentTypeId
  form.groupTypeNameTh = item.groupTypeNameTh
  selectedOrder.value = item.sortOrder
  form.isCopyAllowed = item.isCopyAllowed
  form.isCore = item.isCore

  isFormOpen.value = true
}

const applyPresetName = (name: string) => {
  form.groupTypeNameTh = name
}

const validateForm = () => {
  if (!form.componentTypeId || form.componentTypeId <= 0) {
    errorMessage.value = 'กรุณาเลือกหมวดวิชา'
    return false
  }

  if (!form.groupTypeNameTh.trim()) {
    errorMessage.value = 'กรุณากรอกชื่อกลุ่มวิชา'
    return false
  }

  const isDuplicateName = groupTypes.value.some((item) => {
    return (
      item.componentTypeId === form.componentTypeId &&
      item.groupTypeNameTh.trim() === form.groupTypeNameTh.trim() &&
      item.groupTypeId !== editingId.value
    )
  })

  if (isDuplicateName) {
    errorMessage.value = 'ชื่อกลุ่มวิชานี้มีอยู่แล้วในหมวดวิชานี้'
    return false
  }

  return true
}

const submitForm = async () => {
  if (saving.value) return
  errorMessage.value = ''

  if (contextualComponentTypeId.value !== null) {
    form.componentTypeId = contextualComponentTypeId.value
  }

  if (!validateForm()) return

  saving.value = true
  try {
    if (editingId.value) {
      const payload: UpdateGroupTypeRequest = {
        componentTypeId: form.componentTypeId,
        groupTypeNameTh: form.groupTypeNameTh.trim(),
        isCopyAllowed: form.isCopyAllowed,
        isCore: form.isCore,
      }

      await groupTypeService.update(editingId.value, payload)
      const currentOrder = groupTypes.value.find((item) => item.groupTypeId === editingId.value)?.sortOrder
      if (currentOrder !== selectedOrder.value) await groupTypeService.reorder(editingId.value, selectedOrder.value)
    } else {
      await groupTypeService.create({
        componentTypeId: form.componentTypeId,
        groupTypeNameTh: form.groupTypeNameTh.trim(),
        isCopyAllowed: form.isCopyAllowed,
        isCore: form.isCore,
      })
    }

    isFormOpen.value = false
    await loadGroupTypes()
  } catch (error) {
    errorMessage.value = getApiErrorMessage(error, 'บันทึกข้อมูลประเภทกลุ่มวิชาไม่สำเร็จ')
  } finally { saving.value = false }
}

const deleteGroupType = async (id: number) => {
  const confirmed = await confirm('ต้องการลบประเภทกลุ่มวิชานี้หรือไม่?')

  if (!confirmed) return

  try {
    await groupTypeService.remove(id)
    await loadGroupTypes()
  } catch {
    errorMessage.value =
      'ลบข้อมูลไม่สำเร็จ อาจมีกลุ่มวิชานี้ถูกใช้งานอยู่ในโครงสร้างหลักสูตร'
  }
}

useAutoFilter(search, loadGroupTypes)
onMounted(async () => {
  await loadComponentTypes()
  if (contextualComponentTypeId.value !== null) {
    filterComponentTypeId.value = contextualComponentTypeId.value
  }
  await loadGroupTypes()
})
</script>

<template>
  <section class="min-w-0 text-base text-slate-900">
    <nav v-if="isContextual" class="breadcrumb">
      <span>ข้อมูลตั้งต้น</span>
      <span>›</span>
      <RouterLink to="/component-types">ประเภทหมวดวิชา</RouterLink>
      <span>›</span>
      <span>ประเภทกลุ่มวิชา</span>
    </nav>

    <div class="mb-6 flex flex-wrap items-end justify-between gap-4 items-center">
      <div>
        <h1>
          {{ isContextual
            ? `ประเภทกลุ่มวิชาในหมวด: ${contextComponentType?.componentTypeNameTh ?? ''}`
            : 'ประเภทกลุ่มวิชา' }}
        </h1>
        <p>กำหนดกลุ่มวิชาที่อยู่ภายใต้แต่ละหมวดวิชา</p>
      </div>

      <div class="header-actions">
        <button v-if="isContextual" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="router.push('/component-types')">
          กลับไปประเภทหมวดวิชา
        </button>
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCreateForm">+ เพิ่มประเภทกลุ่มวิชา</button>
      </div>
    </div>

    <div class="mb-4 flex flex-wrap items-end gap-4 rounded-2xl border border-blue-200 bg-blue-50/70 p-5 shadow-sm gap-3">
      <select v-if="!isContextual" v-model="filterComponentTypeId" @change="loadGroupTypes">
        <option :value="null">ทุกหมวดวิชา</option>

        <option
          v-for="item in componentTypes"
          :key="item.componentTypeId"
          :value="item.componentTypeId"
        >
          {{ item.componentTypeNameTh }}
        </option>
      </select>

      <input
        v-model="search"
        type="text"
        placeholder="ค้นหาชื่อกลุ่มวิชา"
        @keyup.enter="loadGroupTypes"
      />

    </div>

    <div class="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
      <table>
        <thead>
          <tr>
            <th v-if="!isContextual">หมวดวิชา</th>
            <th>ชื่อกลุ่มวิชา</th>
            <th>ลำดับ</th>
            <th>กลุ่มแกน</th>
            <th>การคัดลอก</th>
            <th class="flex flex-wrap items-center justify-end gap-3 text-right">จัดการ</th>
          </tr>
        </thead>

        <tbody>
          <tr v-if="loading">
            <td :colspan="isContextual ? 3 : 4">กำลังโหลดข้อมูล...</td>
          </tr>

          <tr v-else-if="groupTypes.length === 0">
            <td :colspan="isContextual ? 3 : 4">ไม่พบข้อมูล</td>
          </tr>

          <tr v-for="item in groupTypes" :key="item.groupTypeId">
            <td v-if="!isContextual">{{ item.componentTypeNameTh }}</td>
            <td>{{ item.groupTypeNameTh }}</td>
            <td>{{ item.sortOrder }}</td>
            <td>{{ item.isCore ? 'ใช่' : 'ไม่ใช่' }}</td>
            <td>{{ componentTypes.find(x => x.componentTypeId === item.componentTypeId)?.isCopyAllowed ? 'อนุญาตตามหมวด' : (item.isCopyAllowed ? 'อนุญาต' : 'ไม่อนุญาต') }}</td>
            <td class="flex flex-wrap items-center justify-end gap-3 text-right">
              <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openEditForm(item)">
                แก้ไข
              </button>

              <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="deleteGroupType(item.groupTypeId)">
                ลบ
              </button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

<!-- ================= MODAL ================= -->
    <Transition name="modal">
      <div v-if="isFormOpen" class="fixed inset-0 z-[100] flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm">
        <div class="modal-box w-full max-w-2xl max-h-[90vh] overflow-y-auto rounded-3xl bg-white shadow-2xl">
          
          <!-- Modal Header -->
          <div class="sticky top-0 z-10 flex items-center justify-between border-b border-slate-100 bg-white/80 p-6 backdrop-blur-md">
            <h2 class="text-xl font-bold text-slate-800">
              {{ editingId ? 'แก้ไขประเภทกลุ่มวิชา' : 'เพิ่มประเภทกลุ่มวิชา' }}
            </h2>
            <button 
              class="flex h-10 w-10 items-center justify-center rounded-full text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-600" 
              @click="isFormOpen = false"
              type="button"
            >
              <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 6 6 18"/><path d="m6 6 12 12"/></svg>
            </button>
          </div>

          <!-- Modal Body -->
          <form @submit.prevent="submitForm" class="p-6">
            <div class="grid grid-cols-1 gap-5 md:grid-cols-2">
              
              <!-- Context Note -->
              <div v-if="isContextual" class="col-span-full rounded-xl bg-blue-50 p-4 text-sm font-medium text-blue-800 border border-blue-100 flex items-center gap-2">
                <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4"/><path d="M12 8h.01"/></svg>
                หมวดวิชา: {{ contextComponentType?.componentTypeNameTh }}
              </div>

              <!-- Component Type Select -->
              <div v-if="!isContextual" class="col-span-full">
                <label class="mb-2 block text-sm font-semibold text-slate-700">หมวดวิชา <span class="text-red-500">*</span></label>
                <select
                  v-model="form.componentTypeId"
                  required
                  class="w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-base outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                >
                  <option :value="0" disabled>-- เลือกหมวดวิชา --</option>
                  <option
                    v-for="item in componentTypes"
                    :key="item.componentTypeId"
                    :value="item.componentTypeId"
                  >
                    {{ item.componentTypeNameTh }}
                  </option>
                </select>
              </div>

              <!-- Group Type Name Input -->
              <div class="col-span-full">
                <label class="mb-2 block text-sm font-semibold text-slate-700">ชื่อกลุ่มวิชา <span class="text-red-500">*</span></label>
                <input
                  v-model="form.groupTypeNameTh"
                  list="group-type-presets"
                  required
                  placeholder="เช่น กลุ่มวิชาเอกบังคับ"
                  class="w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-base outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10"
                />
              </div>

              <!-- Order Select (Edit Mode) -->
              <div v-if="editingId" class="col-span-full md:col-span-1">
                <label class="mb-2 block text-sm font-semibold text-slate-700">ลำดับการแสดงผล</label>
                <select 
                  v-model.number="selectedOrder" 
                  :disabled="saving"
                  class="w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-base outline-none transition focus:border-blue-500 focus:ring-4 focus:ring-blue-500/10 disabled:bg-slate-50"
                >
                  <option v-for="order in groupTypes.filter(item => item.componentTypeId === form.componentTypeId).length" :key="order" :value="order">
                    ลำดับที่ {{ order }}
                  </option>
                </select>
              </div>

              <!-- Options (Checkboxes rendered as modern cards) -->
              <div class="col-span-full grid grid-cols-1 gap-4 md:grid-cols-2 mt-2">
                
                <label class="relative flex cursor-pointer items-start gap-4 rounded-xl border border-slate-200 bg-slate-50 p-4 transition-all hover:bg-slate-100 has-[:checked]:border-blue-500 has-[:checked]:bg-blue-50/50">
                  <div class="flex h-5 items-center">
                    <input v-model="form.isCore" type="checkbox" class="h-5 w-5 rounded border-slate-300 text-blue-600 focus:ring-blue-600" />
                  </div>
                  <div class="flex flex-col">
                    <span class="text-sm font-semibold text-slate-900">เป็นกลุ่มวิชาแกน</span>
                    <span class="text-xs text-slate-500">กำหนดให้เป็นกลุ่มวิชาหลักของหลักสูตร</span>
                  </div>
                </label>

                <label v-if="!componentTypes.find(x => x.componentTypeId === form.componentTypeId)?.isCopyAllowed" class="relative flex cursor-pointer items-start gap-4 rounded-xl border border-slate-200 bg-slate-50 p-4 transition-all hover:bg-slate-100 has-[:checked]:border-blue-500 has-[:checked]:bg-blue-50/50">
                  <div class="flex h-5 items-center">
                    <input v-model="form.isCopyAllowed" type="checkbox" class="h-5 w-5 rounded border-slate-300 text-blue-600 focus:ring-blue-600" />
                  </div>
                  <div class="flex flex-col">
                    <span class="text-sm font-semibold text-slate-900">อนุญาตให้คัดลอก</span>
                    <span class="text-xs text-slate-500">สามารถคัดลอกรายวิชาในกลุ่มนี้ได้</span>
                  </div>
                </label>
                <div v-else class="flex items-center rounded-xl border border-slate-200 bg-slate-50 p-4 opacity-70">
                   <div class="flex flex-col">
                    <span class="text-sm font-semibold text-slate-900">การคัดลอก</span>
                    <span class="text-xs text-slate-500">อนุญาตตามหมวดวิชาหลักแล้ว</span>
                  </div>
                </div>

              </div>
            </div>

            <!-- Modal Footer (Actions) -->
            <div class="col-span-full mt-8 flex flex-wrap items-center justify-end gap-3 border-t border-slate-100 pt-6">
              <button 
                type="button" 
                class="inline-flex min-h-[44px] items-center justify-center rounded-xl bg-white px-5 text-base font-semibold text-slate-700 border border-slate-300 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" 
                @click="isFormOpen = false"
              >
                ยกเลิก
              </button>

              <button 
                type="submit" 
                :disabled="saving" 
                class="inline-flex min-h-[44px] items-center justify-center rounded-xl bg-blue-600 px-6 text-base font-semibold text-white shadow-sm transition hover:bg-blue-700 focus:ring-4 focus:ring-blue-500/20 disabled:cursor-not-allowed disabled:opacity-50"
              >
                <svg v-if="saving" class="mr-2 h-5 w-5 animate-spin text-white" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24"><circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle><path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path></svg>
                {{ saving ? 'กำลังบันทึก...' : 'บันทึกข้อมูล' }}
              </button>
            </div>
          </form>

        </div>
      </div>
    </Transition>
  </section>
</template>
<style scoped>
/* ================= PAGE & TABLE STYLES (ของเดิมที่ยังต้องใช้) ================= */
.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 24px;
}

.header-actions,
.breadcrumb {
  display: flex;
  align-items: center;
  gap: 10px;
}

.breadcrumb {
  margin-bottom: 14px;
  color: #64748b;
}

.breadcrumb a {
  color: #2563eb;
  text-decoration: none;
}

.context-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: #eff6ff;
  color: #1e40af;
}

.page-header h1 {
  margin: 0;
}

.page-header p {
  margin: 6px 0 0;
  color: #64748b;
}

.toolbar {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  margin-bottom: 16px;
}

.toolbar select {
  width: 260px;
}

.toolbar input {
  width: 320px;
}

input,
select,
textarea {
  width: 100%;
  padding: 10px 12px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  font-size: 16px;
}

button {
  padding: 9px 14px;
  border: none;
  border-radius: 10px;
  cursor: pointer;
}

button.primary,
.primary {
  background: #2563eb;
  color: white;
}

button.danger {
  background: #ef4444;
  color: white;
}

button.ghost {
  background: transparent;
}

.table-card {
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  overflow: hidden;
}

table {
  width: 100%;
  border-collapse: collapse;
}

th,
td {
  padding: 12px 14px;
  border-bottom: 1px solid #e2e8f0;
  text-align: left;
  vertical-align: top;
}

th {
  background: #f8fafc;
}

.actions {
  white-space: nowrap;
  text-align: right;
}

.actions button {
  margin-left: 6px;
}

.error {
  color: #dc2626;
  margin-bottom: 12px;
}

/* ================= NEW MODAL TRANSITIONS ================= */
.modal-enter-active,
.modal-leave-active {
  transition: opacity 0.3s ease;
}

.modal-enter-from,
.modal-leave-to {
  opacity: 0;
}

/* ทำให้กล่อง Modal มีเอฟเฟกต์เด้ง (Bouncy) เบาๆ ตอนเปิด */
.modal-enter-active .modal-box {
  transition: all 0.3s cubic-bezier(0.34, 1.56, 0.64, 1);
}

.modal-leave-active .modal-box {
  transition: all 0.2s ease-in;
}

/* ตอนเริ่มเปิดและตอนปิด ให้กล่องเล็กลงนิดนึงและเลื่อนลงล่างหน่อยๆ */
.modal-enter-from .modal-box,
.modal-leave-to .modal-box {
  opacity: 0;
  transform: scale(0.95) translateY(10px);
}
</style>