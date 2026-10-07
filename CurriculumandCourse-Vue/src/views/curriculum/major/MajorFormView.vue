<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'

import { curriculumService } from '@/services/curriculumService'
import { majorService } from '@/services/majorService'
import { majorMasterService } from '@/services/majorMasterService'
import { useAppAlert } from '@/composables/useAppAlert'
import { resolveBackendUrl } from '@/config/apiConfig'
import { splitStoredFilePaths, storedFileName } from '@/utils/documentFiles'

import type { CreateMajorRequest } from '@/models/major'
import type { MajorMaster } from '@/models/major-master'

const route = useRoute()
const router = useRouter()
const alert = useAppAlert()

const majorId = Number(route.params.majorId) || null

const routeCurriculumId =
  Number(route.params.curriculumId) ||
  Number(route.query.curriculumId) ||
  0

const saving = ref(false)
const loading = ref(false)
const careerFiles = ref<File[]>([])
const tqf2Files = ref<File[]>([])
const existingCareerFiles = ref<string[]>([])
const existingTqf2Files = ref<string[]>([])

const curriculumName = ref('')
const majorMasters = ref<MajorMaster[]>([])

const form = reactive<CreateMajorRequest>({
  curriculumId: routeCurriculumId,
  majorMasterId: 0,
  majorCode: '',

  majorNameTh: '',
  majorNameEn: null,
  description: null,
  minTotalCredits: 0,
  status: 'ACTIVE',
})

const selectedMajorMaster = computed(() =>
  majorMasters.value.find((item) => item.majorMasterId === form.majorMasterId) ?? null,
)

watch(
  () => form.majorMasterId,
  (id) => {
    const master = majorMasters.value.find((item) => item.majorMasterId === id)
    if (!master) return
    form.majorNameTh = master.nameTh
    form.majorNameEn = master.nameEn
  },
)

const back = () => {
  if (form.curriculumId) {
    return router.push(
      `/curriculums/${form.curriculumId}/majors`,
    )
  }

  return router.push('/curriculums')
}

const loadCurriculumName = async () => {
  if (!form.curriculumId) {
    curriculumName.value = ''
    return
  }

  const response =
    await curriculumService.getById(
      form.curriculumId,
    )

  curriculumName.value =
    response.data.curriculumNameTh ?? '-'
}

const selectFiles = (event: Event, target: 'career' | 'tqf2') => {
  const input = event.target as HTMLInputElement
  const selected = Array.from(input.files ?? []).filter(
    (file) => file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf'),
  )

  if (target === 'career') careerFiles.value = selected
  else tqf2Files.value = selected
}

const removeExistingFile = async (target: 'career' | 'tqf2', filePath: string) => {
  if (!majorId) return
  if (!confirm(`ต้องการลบไฟล์ “${storedFileName(filePath)}” หรือไม่?`)) return

  try {
    const response =
      target === 'career'
        ? await majorService.deleteCareerFile(majorId, filePath)
        : await majorService.deleteTqf2File(majorId, filePath)

    existingCareerFiles.value = splitStoredFilePaths(response.data.careerFilePaths)
    existingTqf2Files.value = splitStoredFilePaths(response.data.tqf2FilePaths)
    alert.success('ลบไฟล์สำเร็จ')
  } catch {
    alert.error('ลบไฟล์ไม่สำเร็จ')
  }
}

onMounted(async () => {
  loading.value = true

  try {
    majorMasters.value = (await majorMasterService.getAll({ pageIndex: 1, pageSize: 100, status: 'ACTIVE' })).data.data
    /*
      Edit:
      โหลด Major ก่อน เพราะ curriculumId
      ต้องยึดจาก Major ที่มีอยู่จริง
    */
    if (majorId) {
      const response =
        await majorService.getById(majorId)

      Object.assign(form, response.data)
      existingCareerFiles.value = splitStoredFilePaths(response.data.careerFilePaths)
      existingTqf2Files.value = splitStoredFilePaths(response.data.tqf2FilePaths)
    } else {
      /*
        Create:
        ต้องเข้ามาจาก Curriculum เท่านั้น
      */
      if (!routeCurriculumId) {
        alert.error(
          'ไม่พบหลักสูตร กรุณาเลือกหลักสูตรก่อนเพิ่มสาขาวิชา',
        )

        await router.push('/curriculums')
        return
      }

      form.curriculumId =
        routeCurriculumId
    }

    await loadCurriculumName()
  } catch {
    alert.error(
      'ไม่สามารถโหลดข้อมูลสาขาวิชาได้',
    )
  } finally {
    loading.value = false
  }
})

const save = async () => {
  if (!form.curriculumId) {
    alert.error('ไม่พบข้อมูลหลักสูตร')
    return
  }

  if (!form.majorMasterId) {
    alert.error('กรุณาเลือกวิชาเอก / สาขา')
    return
  }


  saving.value = true

  try {
    const payload = {
      ...form,

      /*
        ยืนยันว่าใช้ curriculumId
        ที่มาจาก context เดิม
      */
      curriculumId:
        form.curriculumId,

      majorNameTh:
        form.majorNameTh.trim(),

      majorNameEn:
        form.majorNameEn?.trim() || null,

      description:
        form.description?.trim() || null,

    }

    let savedMajorId = majorId

    if (majorId) {
      await majorService.update(majorId, payload)
    } else {
      const created = await majorService.create(payload)
      savedMajorId = created.data.majorId
    }

    if (!savedMajorId) throw new Error('Missing major id after save')

    if (careerFiles.value.length) {
      await majorService.uploadCareerFiles(savedMajorId, careerFiles.value)
    }

    if (tqf2Files.value.length) {
      await majorService.uploadTqf2Files(savedMajorId, tqf2Files.value)
    }

    alert.success('บันทึกข้อมูลสาขาวิชาและเอกสารสำเร็จ')

    await back()
  } catch {
    alert.error(
      'บันทึกข้อมูลสาขาวิชาไม่สำเร็จ',
    )
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900">
    <header class="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p class="mb-1 text-base font-semibold text-blue-700">การจัดการหลักสูตร</p>
        <h1 class="m-0 text-2xl font-bold tracking-tight">
          {{ majorId ? 'แก้ไขวิชาเอก / สาขาในหลักสูตร' : 'เพิ่มวิชาเอก / สาขาในหลักสูตร' }}
        </h1>
        <p class="mt-1.5 text-base text-slate-500">
          เลือกสาขาจากข้อมูลตั้งต้น แล้วกำหนดรายละเอียดที่ใช้เฉพาะในหลักสูตรนี้
        </p>
      </div>
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="back">กลับ</button>
    </header>

    <div v-if="loading" class="rounded-xl border border-slate-200 bg-white px-6 py-16 text-center text-slate-500 shadow-sm">
      กำลังโหลดข้อมูล...
    </div>

    <form v-else class="grid gap-5 [&_input]:min-h-11 [&_input]:w-full [&_input]:rounded-xl [&_input]:border [&_input]:border-slate-300 [&_input]:bg-white [&_input]:px-3 [&_input]:text-base [&_input]:text-slate-900 [&_input]:outline-none [&_input]:transition [&_input]:focus:border-blue-500 [&_input]:focus:ring-2 [&_input]:focus:ring-blue-100 [&_select]:min-h-11 [&_select]:w-full [&_select]:rounded-xl [&_select]:border [&_select]:border-slate-300 [&_select]:bg-white [&_select]:px-3 [&_select]:text-base [&_select]:text-slate-900 [&_select]:outline-none [&_select]:transition [&_select]:focus:border-blue-500 [&_select]:focus:ring-2 [&_select]:focus:ring-blue-100 [&_textarea]:min-h-24 [&_textarea]:w-full [&_textarea]:resize-y [&_textarea]:rounded-xl [&_textarea]:border [&_textarea]:border-slate-300 [&_textarea]:bg-white [&_textarea]:px-3 [&_textarea]:py-2 [&_textarea]:text-base [&_textarea]:text-slate-900 [&_textarea]:outline-none [&_textarea]:transition [&_textarea]:focus:border-blue-500 [&_textarea]:focus:ring-2 [&_textarea]:focus:ring-blue-100" @submit.prevent="save">
      <section class="rounded-xl border border-blue-200 bg-blue-50/60 p-5">
        <div class="grid gap-3 sm:grid-cols-2">
          <div>
            <span class="text-base font-semibold text-slate-500">หลักสูตร</span>
            <strong class="mt-1 block text-slate-900">{{ curriculumName || '-' }}</strong>
          </div>
          <div>
            <span class="text-base font-semibold text-slate-500">การเชื่อมข้อมูล</span>
            <strong class="mt-1 block text-blue-800">เลือกจาก MajorMaster</strong>
          </div>
        </div>
      </section>

      <section class="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <div class="mb-5 border-b border-slate-100 pb-4">
          <h2 class="m-0 text-lg font-bold">วิชาเอก / สาขา</h2>
          <p class="mt-1 text-base text-slate-500">กำหนดรหัสสาขาสำหรับหลักสูตรนี้ และเลือกชื่อจากข้อมูลตั้งต้น</p>
        </div>

        <div class="grid gap-4">
          <label class="grid gap-1.5 text-base font-semibold text-slate-700">
            วิชาเอก / สาขากลาง <span class="text-red-600">*</span>
            <select v-model.number="form.majorMasterId" required>
              <option :value="0">-- เลือกวิชาเอก / สาขา --</option>
              <option v-for="master in majorMasters" :key="master.majorMasterId" :value="master.majorMasterId">
                {{ master.nameTh }}
              </option>
            </select>
          </label>

          <label class="grid gap-1.5 text-base font-semibold text-slate-700">
            รหัสสาขาในหลักสูตร <span class="text-red-600">*</span>
            <input v-model="form.majorCode" required maxlength="30" placeholder="เช่น CS" />
          </label>

          <div v-if="selectedMajorMaster" class="grid gap-3 rounded-xl border border-blue-100 bg-blue-50/60 p-4 sm:grid-cols-2">
            <div>
              <span class="block text-base font-semibold text-slate-500">ชื่อภาษาไทย</span>
              <strong class="mt-1 block text-slate-900">{{ selectedMajorMaster.nameTh }}</strong>
            </div>
            <div>
              <span class="block text-base font-semibold text-slate-500">ชื่อภาษาอังกฤษ</span>
              <strong class="mt-1 block text-slate-900">{{ selectedMajorMaster.nameEn || '-' }}</strong>
            </div>
          </div>
        </div>
      </section>

      <section class="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <div class="mb-5 border-b border-slate-100 pb-4">
          <h2 class="m-0 text-lg font-bold">รายละเอียดในหลักสูตร</h2>
          <p class="mt-1 text-base text-slate-500">ข้อมูลส่วนนี้เป็นบริบทของสาขาภายในหลักสูตรปัจจุบัน</p>
        </div>

        <div class="grid gap-4 md:grid-cols-2">
          <label class="grid gap-1.5 text-base font-semibold text-slate-700">
            หน่วยกิตรวมขั้นต่ำ
            <input v-model.number="form.minTotalCredits" type="number" min="0" />
          </label>


          <label class="grid gap-1.5 text-base font-semibold text-slate-700">
            สถานะ
            <select v-model="form.status">
              <option value="ACTIVE">กำลังใช้งาน</option>
              <option value="INACTIVE">ปิดสาขา</option>
            </select>
          </label>

          <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
            หมายเหตุ
            <textarea v-model="form.description" rows="4" placeholder="ระบุหมายเหตุของสาขาวิชา" />
          </label>

          <div class="grid gap-4 md:col-span-2 md:grid-cols-2">
            <section class="rounded-xl border border-slate-200 bg-slate-50 p-4">
              <div class="mb-3">
                <h3 class="m-0 text-base font-bold text-slate-900">ไฟล์แนวทางอาชีพ</h3>
                <p class="mt-1 text-sm font-normal text-slate-500">แนบ PDF ได้มากกว่า 1 ไฟล์</p>
              </div>

              <div v-if="existingCareerFiles.length" class="mb-3 grid gap-2">
                <div
                  v-for="filePath in existingCareerFiles"
                  :key="filePath"
                  class="flex min-w-0 items-center justify-between gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2"
                >
                  <a
                    class="min-w-0 truncate font-medium text-blue-700 hover:underline"
                    :href="resolveBackendUrl(filePath)"
                    target="_blank"
                    rel="noopener"
                  >
                    {{ storedFileName(filePath) }}
                  </a>
                  <button
                    type="button"
                    class="shrink-0 rounded-lg border border-red-200 bg-red-50 px-3 py-1.5 text-sm font-semibold text-red-700 hover:bg-red-100"
                    @click="removeExistingFile('career', filePath)"
                  >
                    ลบ
                  </button>
                </div>
              </div>

              <input
                type="file"
                accept=".pdf,application/pdf"
                multiple
                @change="selectFiles($event, 'career')"
              />
              <p v-if="careerFiles.length" class="mt-2 text-sm font-normal text-slate-500">
                เลือกใหม่ {{ careerFiles.length }} ไฟล์
              </p>
            </section>

            <section class="rounded-xl border border-slate-200 bg-slate-50 p-4">
              <div class="mb-3">
                <h3 class="m-0 text-base font-bold text-slate-900">ไฟล์ มคอ.2</h3>
                <p class="mt-1 text-sm font-normal text-slate-500">เอกสาร มคอ.2 ของวิชาเอก / สาขานี้</p>
              </div>

              <div v-if="existingTqf2Files.length" class="mb-3 grid gap-2">
                <div
                  v-for="filePath in existingTqf2Files"
                  :key="filePath"
                  class="flex min-w-0 items-center justify-between gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2"
                >
                  <a
                    class="min-w-0 truncate font-medium text-blue-700 hover:underline"
                    :href="resolveBackendUrl(filePath)"
                    target="_blank"
                    rel="noopener"
                  >
                    {{ storedFileName(filePath) }}
                  </a>
                  <button
                    type="button"
                    class="shrink-0 rounded-lg border border-red-200 bg-red-50 px-3 py-1.5 text-sm font-semibold text-red-700 hover:bg-red-100"
                    @click="removeExistingFile('tqf2', filePath)"
                  >
                    ลบ
                  </button>
                </div>
              </div>

              <input
                type="file"
                accept=".pdf,application/pdf"
                multiple
                @change="selectFiles($event, 'tqf2')"
              />
              <p v-if="tqf2Files.length" class="mt-2 text-sm font-normal text-slate-500">
                เลือกใหม่ {{ tqf2Files.length }} ไฟล์
              </p>
            </section>
          </div>
        </div>
      </section>

      <footer class="sticky bottom-4 z-20 flex flex-wrap justify-end gap-2 rounded-xl border border-slate-200 bg-white/95 p-4 shadow-lg backdrop-blur">
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="back">ยกเลิก</button>
        <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 min-w-32" :disabled="saving || loading">
          {{ saving ? 'กำลังบันทึก...' : majorId ? 'บันทึกการแก้ไข' : 'เพิ่มสาขาในหลักสูตร' }}
        </button>
      </footer>
    </form>
  </section>
</template>
