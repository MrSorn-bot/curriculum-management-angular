<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { curriculumService } from '@/services/curriculumService'
import { curriculumTransferService } from '@/services/curriculumTransferService'
import { useAuthStore } from '@/stores/auth'
import { getApiErrorMessage } from '@/utils/apiError'
import { resolveBackendUrl } from '@/config/apiConfig'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'
import type { Curriculum } from '@/models/curriculum'
import type {
  CurriculumTransfer,
  CreateCurriculumTransferRequest,
} from '@/models/curriculum-transfer'

const authStore = useAuthStore()
const canManage = computed(() => authStore.isStaff)

const curriculums = ref<Curriculum[]>([])
const items = ref<CurriculumTransfer[]>([])
const loading = ref(false)
const saving = ref(false)
const error = ref('')
const open = ref(false)
const editingId = ref<number | null>(null)
const pendingFiles = ref<File[]>([])

const form = reactive<CreateCurriculumTransferRequest>({
  oldCurriculumId: 0,
  newCurriculumId: 0,
  status: 'ACTIVE',
})

const sortedCurriculums = computed(() =>
  [...curriculums.value].sort(
    (a, b) =>
      Number(a.curriculumYear) - Number(b.curriculumYear) ||
      (a.curriculumNameTh ?? '').localeCompare(b.curriculumNameTh ?? '', 'th'),
  ),
)

const curriculumLabel = (item: Curriculum) =>
  `${item.curriculumCode} — ${item.curriculumNameTh} (พ.ศ. ${item.curriculumYear})`

const transferCurriculumLabel = (
  code: string,
  name: string,
  year: number,
) => `${code} — ${name} (พ.ศ. ${year})`

const filesOf = (item: CurriculumTransfer) =>
  splitStoredFilePaths(item.comparisonFilePaths)

const load = async () => {
  loading.value = true
  error.value = ''

  try {
    const [curriculumResponse, transferResponse] = await Promise.all([
      curriculumService.getAll({ pageIndex: 1, pageSize: 500 }),
      curriculumTransferService.getAll({ pageIndex: 1, pageSize: 500 }),
    ])

    curriculums.value = curriculumResponse.data.data
    items.value = transferResponse.data.data
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'โหลดข้อมูลไม่สำเร็จ')
  } finally {
    loading.value = false
  }
}

const resetForm = () => {
  Object.assign(form, {
    oldCurriculumId: 0,
    newCurriculumId: 0,
    status: 'ACTIVE',
  })
  pendingFiles.value = []
  error.value = ''
}

const create = () => {
  editingId.value = null
  resetForm()
  open.value = true
}

const edit = (item: CurriculumTransfer) => {
  editingId.value = item.curriculumTransferId
  Object.assign(form, {
    oldCurriculumId: item.oldCurriculumId,
    newCurriculumId: item.newCurriculumId,
    status: item.status,
  })
  pendingFiles.value = []
  error.value = ''
  open.value = true
}

const selectFiles = (event: Event) => {
  const input = event.target as HTMLInputElement
  pendingFiles.value = Array.from(input.files ?? []).filter(
    (file) => file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf'),
  )
}

const save = async () => {
  error.value = ''

  if (!form.oldCurriculumId || !form.newCurriculumId) {
    error.value = 'กรุณาเลือกหลักสูตรเก่าและหลักสูตรใหม่'
    return
  }

  if (form.oldCurriculumId === form.newCurriculumId) {
    error.value = 'หลักสูตรเก่าและหลักสูตรใหม่ต้องเป็นคนละหลักสูตร'
    return
  }

  if (!editingId.value && pendingFiles.value.length === 0) {
    error.value = 'กรุณาแนบเอกสารการเทียบหลักสูตรอย่างน้อย 1 ไฟล์'
    return
  }

  saving.value = true
  let savedId = editingId.value

  try {
    if (editingId.value) {
      const response = await curriculumTransferService.update(editingId.value, { ...form })
      savedId = response.data.curriculumTransferId
    } else {
      const response = await curriculumTransferService.create({ ...form })
      savedId = response.data.curriculumTransferId
      // If file upload fails, keep editing the newly created row so the user can retry.
      editingId.value = savedId
    }

    if (savedId && pendingFiles.value.length) {
      await curriculumTransferService.uploadFiles(savedId, pendingFiles.value)
    }

    open.value = false
    resetForm()
    await load()
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'บันทึกข้อมูลไม่สำเร็จ')
  } finally {
    saving.value = false
  }
}

const removeFile = async (item: CurriculumTransfer, filePath: string) => {
  if (!confirm(`ต้องการลบไฟล์ “${storedFileName(filePath)}” หรือไม่?`)) return

  try {
    await curriculumTransferService.deleteFile(item.curriculumTransferId, filePath)
    await load()
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'ลบไฟล์ไม่สำเร็จ')
  }
}

const remove = async (item: CurriculumTransfer) => {
  if (!confirm('ต้องการลบรายการการเทียบหลักสูตรและไฟล์ที่แนบทั้งหมดหรือไม่?')) return

  try {
    await curriculumTransferService.remove(item.curriculumTransferId)
    await load()
  } catch (reason) {
    error.value = getApiErrorMessage(reason, 'ลบข้อมูลไม่สำเร็จ')
  }
}

onMounted(load)
</script>

<template>
  <section class="grid gap-5 text-slate-900">
    <header class="flex flex-wrap items-center justify-between gap-4">
      <div>
        <h1 class="m-0 text-3xl font-bold text-blue-950">เอกสารการเทียบหลักสูตรเก่า–ใหม่</h1>
        <p class="mt-1.5 text-slate-500">เลือกหลักสูตรเก่าและหลักสูตรใหม่ แล้วแนบเอกสารผลการเทียบในรูปแบบ PDF</p>
      </div>
      <div class="flex flex-wrap gap-2">
        <button
          v-if="canManage"
          type="button"
          class="rounded-lg bg-purple-600 px-4 py-2.5 font-semibold text-white hover:bg-purple-700"
          @click="create"
        >
          + เพิ่มเอกสารการเทียบ
        </button>
      </div>
    </header>

    <p v-if="error && !open" class="rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-red-700">
      {{ error }}
    </p>

    <div class="overflow-x-auto rounded-xl border border-purple-200 bg-white shadow-sm">
      <table class="w-full min-w-[1000px] border-collapse text-left">
        <thead>
          <tr class="bg-purple-50 text-slate-700">
            <th class="px-4 py-3">หลักสูตรเก่า</th>
            <th class="px-4 py-3">หลักสูตรใหม่</th>
            <th class="w-[28%] px-4 py-3">เอกสารแนบ</th>
            <th class="w-[10%] px-4 py-3 text-center">สถานะ</th>
            <th class="w-[18%] px-4 py-3 text-right">จัดการ</th>
          </tr>
        </thead>

        <tbody>
          <tr v-if="loading">
            <td colspan="5" class="bg-purple-50 px-4 py-8 text-center text-purple-700">กำลังโหลดข้อมูล...</td>
          </tr>

          <tr v-else-if="!items.length">
            <td colspan="5" class="px-4 py-8 text-center text-slate-500">
              ยังไม่มีเอกสารการเทียบหลักสูตร
            </td>
          </tr>

          <tr
            v-for="item in items"
            v-else
            :key="item.curriculumTransferId"
            class="border-t border-slate-100 hover:bg-purple-50/40"
          >
            <td class="border-l-4 border-l-purple-500 px-4 py-3">
              <strong>
                {{ transferCurriculumLabel(item.oldCurriculumCode, item.oldCurriculumNameTh, item.oldCurriculumYear) }}
              </strong>
            </td>

            <td class="px-4 py-3">
              <strong>
                {{ transferCurriculumLabel(item.newCurriculumCode, item.newCurriculumNameTh, item.newCurriculumYear) }}
              </strong>
            </td>

            <td class="px-4 py-3">
              <div v-if="filesOf(item).length" class="grid gap-2">
                <div
                  v-for="filePath in filesOf(item)"
                  :key="filePath"
                  class="flex min-w-0 items-center gap-2"
                >
                  <a
                    class="min-w-0 truncate font-medium text-blue-600 hover:underline"
                    :href="resolveBackendUrl(filePath)"
                    target="_blank"
                    rel="noopener"
                  >
                    {{ storedFileName(filePath) }}
                  </a>
                  <button
                    v-if="canManage"
                    type="button"
                    class="shrink-0 text-sm font-semibold text-red-600 hover:underline"
                    @click="removeFile(item, filePath)"
                  >
                    ลบไฟล์
                  </button>
                </div>
              </div>
              <span v-else class="text-slate-400">ยังไม่มีไฟล์</span>
            </td>

            <td class="px-4 py-3 text-center">
              <strong :class="item.status === 'ACTIVE' ? 'text-green-700' : 'text-slate-500'">
                {{ item.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}
              </strong>
            </td>

            <td class="px-4 py-3">
              <div v-if="canManage" class="flex flex-wrap items-center justify-end gap-2">
                <button
                  type="button"
                  class="rounded-lg border border-slate-300 bg-white px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50"
                  @click="edit(item)"
                >
                  แก้ไข / แนบไฟล์
                </button>
                <button
                  type="button"
                  class="rounded-lg bg-red-600 px-3 py-2 font-semibold text-white hover:bg-red-700"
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

    <!-- Modal Form -->
    <Teleport to="body">
      <div
        v-if="canManage && open"
        class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/50 p-4"
        @mousedown.self="open = false"
      >
        <form
          class="grid w-full max-w-2xl gap-5 rounded-2xl bg-white p-6 shadow-2xl"
          @submit.prevent="save"
        >
          <div>
            <h2 class="m-0 text-2xl font-bold text-blue-950">
              {{ editingId ? 'แก้ไข / เพิ่มเอกสารการเทียบ' : 'เพิ่มเอกสารการเทียบหลักสูตร' }}
            </h2>
            <p class="mt-1 text-base text-slate-500">หนึ่งคู่หลักสูตรสามารถแนบ PDF ได้หลายไฟล์</p>
          </div>

          <p
            v-if="error"
            class="m-0 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-red-700"
          >
            {{ error }}
          </p>

          <label class="grid gap-1.5 font-semibold text-slate-700">
            หลักสูตรเก่า <span class="text-red-600">*</span>
            <select v-model.number="form.oldCurriculumId" class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" required>
              <option :value="0">-- เลือกหลักสูตรเก่า --</option>
              <option
                v-for="curriculum in sortedCurriculums"
                :key="curriculum.curriculumId"
                :value="curriculum.curriculumId"
              >
                {{ curriculumLabel(curriculum) }}
              </option>
            </select>
          </label>

          <label class="grid gap-1.5 font-semibold text-slate-700">
            หลักสูตรใหม่ <span class="text-red-600">*</span>
            <select v-model.number="form.newCurriculumId" class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" required>
              <option :value="0">-- เลือกหลักสูตรใหม่ --</option>
              <option
                v-for="curriculum in sortedCurriculums"
                :key="curriculum.curriculumId"
                :value="curriculum.curriculumId"
              >
                {{ curriculumLabel(curriculum) }}
              </option>
            </select>
          </label>

          <label class="grid gap-1.5 font-semibold text-slate-700">
            เอกสารการเทียบหลักสูตร {{ editingId ? '(เพิ่มไฟล์ใหม่)' : '*' }}
            <input
              type="file"
              class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
              accept=".pdf,application/pdf"
              multiple
              @change="selectFiles"
            />
            <span class="text-sm font-normal text-slate-500">
              รองรับ PDF หลายไฟล์ · สูงสุด 50 MB ต่อไฟล์
              <template v-if="pendingFiles.length"> · เลือก {{ pendingFiles.length }} ไฟล์</template>
            </span>
          </label>

          <label class="grid gap-1.5 font-semibold text-slate-700">
            สถานะ
            <select v-model="form.status" class="rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100">
              <option value="ACTIVE">ใช้งาน</option>
              <option value="INACTIVE">ไม่ใช้งาน</option>
            </select>
          </label>

          <div class="mt-2 flex justify-end gap-2 border-t border-slate-100 pt-4">
            <button
              type="button"
              class="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50"
              :disabled="saving"
              @click="open = false"
            >
              ยกเลิก
            </button>
            <button
              type="submit"
              class="rounded-lg bg-blue-600 px-4 py-2.5 font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
              :disabled="saving"
            >
              {{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}
            </button>
          </div>
        </form>
      </div>
    </Teleport>
  </section>
</template>