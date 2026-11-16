<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { majorMasterService } from '@/services/majorMasterService'
import { useAppAlert } from '@/composables/useAppAlert'
import type { MajorMaster, SaveMajorMasterRequest } from '@/models/major-master'

const items = ref<MajorMaster[]>([])
const loading = ref(false)
const saving = ref(false)
const search = ref('')
const statusFilter = ref<string>('ALL')
const dialogOpen = ref(false)
const confirmOpen = ref(false)
const editingId = ref<number | null>(null)
const deletingItem = ref<MajorMaster | null>(null)
const alert = useAppAlert()

const form = reactive<SaveMajorMasterRequest>({
  nameTh: '',
  nameEn: null,
  description: null,
  status: 'ACTIVE',
})

const filteredItems = computed(() => {
  const keyword = search.value.trim().toLocaleLowerCase('th-TH')
  return items.value.filter((item) => {
    const statusMatches = statusFilter.value === 'ALL' || item.status === statusFilter.value
    if (!statusMatches) return false
    if (!keyword) return true
    return [item.nameTh, item.nameEn ?? '']
      .some((value) => value.toLocaleLowerCase('th-TH').includes(keyword))
  })
})

const resetForm = () => {
  editingId.value = null
  Object.assign(form, {
    nameTh: '',
    nameEn: null,
    description: null,
    status: 'ACTIVE',
  })
}

const load = async () => {
  loading.value = true
  try {
    items.value = (await majorMasterService.getAll({ pageIndex: 1, pageSize: 500 })).data.data
  } catch {
    alert.error('ไม่สามารถโหลดข้อมูลวิชาเอก / สาขาได้')
  } finally {
    loading.value = false
  }
}

const openCreate = () => {
  resetForm()
  dialogOpen.value = true
}

const openEdit = (item: MajorMaster) => {
  editingId.value = item.majorMasterId
  Object.assign(form, {
    nameTh: item.nameTh,
    nameEn: item.nameEn,
    description: item.description,
    status: item.status,
  })
  dialogOpen.value = true
}

const closeDialog = () => {
  if (saving.value) return
  dialogOpen.value = false
  resetForm()
}

const save = async () => {
  if (!form.nameTh.trim()) {
    alert.error('กรุณากรอกชื่อภาษาไทย')
    return
  }

  saving.value = true
  try {
    const payload: SaveMajorMasterRequest = {
      nameTh: form.nameTh.trim(),
      nameEn: form.nameEn?.trim() || null,
      description: form.description?.trim() || null,
      status: form.status,
    }
    if (editingId.value) await majorMasterService.update(editingId.value, payload)
    else await majorMasterService.create(payload)

    alert.success(editingId.value ? 'แก้ไขวิชาเอก / สาขาสำเร็จ' : 'เพิ่มวิชาเอก / สาขาสำเร็จ')
    dialogOpen.value = false
    resetForm()
    await load()
  } catch {
    alert.error('บันทึกข้อมูลไม่สำเร็จ กรุณาตรวจสอบข้อมูลอีกครั้ง')
  } finally {
    saving.value = false
  }
}

const askDelete = (item: MajorMaster) => {
  deletingItem.value = item
  confirmOpen.value = true
}

const closeConfirm = () => {
  if (saving.value) return
  confirmOpen.value = false
  deletingItem.value = null
}

const remove = async () => {
  if (!deletingItem.value) return
  saving.value = true
  try {
    await majorMasterService.remove(deletingItem.value.majorMasterId)
    alert.success('ลบวิชาเอก / สาขาสำเร็จ')
    confirmOpen.value = false
    deletingItem.value = null
    await load()
  } catch {
    alert.error('ไม่สามารถลบข้อมูลที่มีการใช้งานอยู่ได้')
  } finally {
    saving.value = false
  }
}

const handleKeydown = (event: KeyboardEvent) => {
  if (event.key !== 'Escape') return
  if (confirmOpen.value) closeConfirm()
  else if (dialogOpen.value) closeDialog()
}

onMounted(() => {
  void load()
  window.addEventListener('keydown', handleKeydown)
})
onBeforeUnmount(() => window.removeEventListener('keydown', handleKeydown))
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-base text-slate-900">
    <header class="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
      <div class="min-w-0">
        <p class="mb-1 text-base font-semibold text-blue-700">ข้อมูลตั้งต้น</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight">วิชาเอก / สาขา</h1>
        <p class="mt-1.5 text-base text-slate-500">
          ข้อมูลสาขากลางสำหรับใช้ร่วมกันในหลายหลักสูตรและจัดประเภทรายวิชา
        </p>
      </div>
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCreate">+ เพิ่มวิชาเอก / สาขา</button>
    </header>

    <div class="grid grid-cols-1 gap-4 rounded-2xl border border-blue-200 bg-blue-50/40 p-4 shadow-sm lg:grid-cols-[minmax(0,1fr)_220px]">
      <label class="grid min-w-0 gap-1.5 text-base font-semibold text-slate-700">
        ค้นหา
        <input
          v-model="search"
          class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
          type="search"
          placeholder="ค้นหาชื่อไทย หรือชื่ออังกฤษ"
        />
      </label>
      <label class="grid gap-1.5 text-base font-semibold text-slate-700">
        สถานะ
        <select v-model="statusFilter">
          <option value="ALL">ทุกสถานะ</option>
          <option value="ACTIVE">ใช้งาน</option>
          <option value="INACTIVE">ไม่ใช้งาน</option>
        </select>
      </label>
    </div>

    <div class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div v-if="loading" class="px-6 py-12 text-center text-slate-500">กำลังโหลดข้อมูล...</div>
      <div v-else-if="!filteredItems.length" class="px-6 py-12 text-center">
        <p class="font-semibold text-slate-700">ไม่พบข้อมูลวิชาเอก / สาขา</p>
        <p class="mt-1 text-base text-slate-500">ลองเปลี่ยนคำค้นหา หรือเพิ่มข้อมูลสาขาใหม่</p>
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 mt-4" type="button" @click="openCreate">+ เพิ่มวิชาเอก / สาขา</button>
      </div>
      <div v-else class="overflow-x-auto">
        <table class="w-full min-w-[960px] table-fixed border-collapse">
          <colgroup>
            <col style="width: 34%" />
            <col style="width: 30%" />
            <col style="width: 14%" />
            <col style="width: 22%" />
          </colgroup>
          <thead>
            <tr>
              <th class="px-4 py-3 text-left align-middle">ชื่อภาษาไทย</th>
              <th class="px-4 py-3 text-left align-middle">ชื่อภาษาอังกฤษ</th>
              <th class="px-4 py-3 text-center align-middle">สถานะ</th>
              <th class="px-4 py-3 text-right align-middle">การจัดการ</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in filteredItems" :key="item.majorMasterId">
              <td class="px-4 py-3 align-middle text-left">
                <div class="font-semibold text-slate-900">{{ item.nameTh }}</div>
                <div v-if="item.description" class="mt-0.5 line-clamp-1 text-base text-slate-500">
                  {{ item.description }}
                </div>
              </td>
              <td class="px-4 py-3 align-middle text-left">{{ item.nameEn || '-' }}</td>
              <td class="px-4 py-3 text-center align-middle">
                <span :class="item.status === 'ACTIVE' ? 'status' : 'inactive'">{{ item.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}</span>
              </td>
              <td class="px-4 py-3 text-right align-middle">
                <div class="flex items-center justify-end gap-2 whitespace-nowrap">
                  <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openEdit(item)">แก้ไข</button>
                  <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="askDelete(item)">ลบ</button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <Teleport to="body">
      <div v-if="dialogOpen" class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="closeDialog">
        <form class="w-full max-w-2xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl [&_input]:min-h-11 [&_input]:w-full [&_input]:rounded-xl [&_input]:border [&_input]:border-slate-300 [&_input]:bg-white [&_input]:px-3 [&_input]:text-base [&_input]:text-slate-900 [&_input]:outline-none [&_input]:transition [&_input]:focus:border-blue-500 [&_input]:focus:ring-2 [&_input]:focus:ring-blue-100 [&_select]:min-h-11 [&_select]:w-full [&_select]:rounded-xl [&_select]:border [&_select]:border-slate-300 [&_select]:bg-white [&_select]:px-3 [&_select]:text-base [&_select]:text-slate-900 [&_select]:outline-none [&_select]:transition [&_select]:focus:border-blue-500 [&_select]:focus:ring-2 [&_select]:focus:ring-blue-100 [&_textarea]:min-h-24 [&_textarea]:w-full [&_textarea]:resize-y [&_textarea]:rounded-xl [&_textarea]:border [&_textarea]:border-slate-300 [&_textarea]:bg-white [&_textarea]:px-3 [&_textarea]:py-2 [&_textarea]:text-base [&_textarea]:text-slate-900 [&_textarea]:outline-none [&_textarea]:transition [&_textarea]:focus:border-blue-500 [&_textarea]:focus:ring-2 [&_textarea]:focus:ring-blue-100" @submit.prevent="save">
          <header class="flex items-start justify-between gap-4 border-b border-slate-100 px-6 py-5">
            <div>
              <h2 class="m-0 text-xl font-bold text-slate-900">
                {{ editingId ? 'แก้ไขวิชาเอก / สาขา' : 'เพิ่มวิชาเอก / สาขา' }}
              </h2>
              <p class="mt-1 text-base text-slate-500">ข้อมูลนี้เป็นข้อมูลกลางและไม่ผูกกับหลักสูตรปีใดปีหนึ่ง</p>
            </div>
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="closeDialog">ปิด</button>
          </header>

          <div class="grid gap-4 px-6 py-5 md:grid-cols-2">
            <label class="grid gap-1.5 text-base font-semibold text-slate-700">
              สถานะ
              <select v-model="form.status">
                <option value="ACTIVE">ใช้งาน</option>
                <option value="INACTIVE">ไม่ใช้งาน</option>
              </select>
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
              ชื่อภาษาไทย <span class="text-red-600">*</span>
              <input v-model="form.nameTh" required placeholder="ชื่อวิชาเอก / สาขา" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
              ชื่อภาษาอังกฤษ
              <input v-model="form.nameEn" placeholder="English name" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
              หมายเหตุ
              <textarea v-model="form.description" rows="4" placeholder="หมายเหตุเพิ่มเติม (ถ้ามี)" />
            </label>
          </div>

          <footer class="flex justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4">
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="closeDialog">ยกเลิก</button>
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 min-w-28" :disabled="saving">
              {{ saving ? 'กำลังบันทึก...' : editingId ? 'บันทึกการแก้ไข' : 'บันทึก' }}
            </button>
          </footer>
        </form>
      </div>

      <div v-if="confirmOpen && deletingItem" class="fixed inset-0 z-[90] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="closeConfirm">
        <section class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
          <h2 class="m-0 text-xl font-bold text-slate-900">ลบวิชาเอก / สาขา</h2>
          <p class="mt-3 text-base leading-6 text-slate-600">
            ต้องการลบ <strong class="text-slate-900">{{ deletingItem.nameTh }}</strong> หรือไม่?
          </p>
          <p class="mt-2 text-base text-red-700">หากข้อมูลนี้ถูกใช้งานอยู่ ระบบจะไม่อนุญาตให้ลบ</p>
          <div class="mt-6 flex justify-end gap-2">
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="closeConfirm">ยกเลิก</button>
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="remove">
              {{ saving ? 'กำลังลบ...' : 'ลบ' }}
            </button>
          </div>
        </section>
      </div>
    </Teleport>
  </section>
</template>
