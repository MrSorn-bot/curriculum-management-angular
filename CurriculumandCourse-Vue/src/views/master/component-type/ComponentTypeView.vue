<script setup lang="ts">

import { onMounted, reactive, ref, watch } from 'vue'

import { useRouter } from 'vue-router'



import { componentTypeService } from '@/services/componentTypeService'

import { useAppAlert } from '@/composables/useAppAlert'
import { useAppConfirm } from '@/composables/useAppConfirm'

import { useAutoFilter } from '@/composables/useAutoFilter'

import { getApiErrorMessage } from '@/utils/apiError'



import type {

  ComponentType,

  CreateComponentTypeRequest,

  UpdateComponentTypeRequest,

} from '@/models/component-type'



const componentTypes = ref<ComponentType[]>([])

const allComponentTypes = ref<ComponentType[]>([])

const router = useRouter()



const loading = ref(false)

const saving = ref(false)

const errorMessage = ref('')

const alert = useAppAlert()
const { confirm } = useAppConfirm()



watch(errorMessage, (message) => {

  if (message) alert.error(message)

})



const isFormOpen = ref(false)

const editingId = ref<number | null>(null)

const selectedOrder = ref(1)

const search = ref('')



const form = reactive<CreateComponentTypeRequest>({

  componentTypeNameTh: '',

  isCopyAllowed: false,

  isFreeElective: false,

})



const resetForm = () => {

  editingId.value = null

  form.componentTypeNameTh = ''

  selectedOrder.value = 1

  form.isCopyAllowed = false

  form.isFreeElective = false

}



const closeForm = () => {

  if (saving.value) return



  isFormOpen.value = false

  resetForm()

}



const loadAllComponentTypes = async () => {

  const firstResponse = await componentTypeService.getAll({

    pageIndex: 1,

    pageSize: 50,

  })



  const firstPage = firstResponse.data



  if (firstPage.totalPages <= 1) {

    allComponentTypes.value = firstPage.data

    return

  }



  const remainingResponses = await Promise.all(

    Array.from({ length: firstPage.totalPages - 1 }, (_, index) =>

      componentTypeService.getAll({

        pageIndex: index + 2,

        pageSize: firstPage.pageSize,

      }),

    ),

  )



  allComponentTypes.value = [

    ...firstPage.data,

    ...remainingResponses.flatMap((response) => response.data.data),

  ]

}



const loadComponentTypes = async () => {

  loading.value = true

  errorMessage.value = ''



  try {

    const response = await componentTypeService.getAll({

      search: search.value.trim() || null,

      pageIndex: 1,

      pageSize: 50,

    })



    componentTypes.value = response.data.data

  } catch {

    errorMessage.value = 'โหลดข้อมูลหมวดวิชาไม่สำเร็จ'

  } finally {

    loading.value = false

  }

}



const openCreateForm = async () => {

  try {

    await loadAllComponentTypes()

    resetForm()

    isFormOpen.value = true

  } catch {

    errorMessage.value = 'โหลดข้อมูลลำดับหมวดวิชาไม่สำเร็จ'

  }

}



const openEditForm = async (item: ComponentType) => {

  try {

    await loadAllComponentTypes()



    editingId.value = item.componentTypeId

    form.componentTypeNameTh = item.componentTypeNameTh

    selectedOrder.value = item.sortOrder

    form.isCopyAllowed = item.isCopyAllowed

    form.isFreeElective = item.isFreeElective



    isFormOpen.value = true

  } catch {

    errorMessage.value = 'โหลดข้อมูลลำดับหมวดวิชาไม่สำเร็จ'

  }

}



const submitForm = async () => {

  if (saving.value) return



  errorMessage.value = ''



  if (!form.componentTypeNameTh.trim()) {

    errorMessage.value = 'กรุณากรอกชื่อหมวดวิชา'

    return

  }



  saving.value = true



  try {

    if (editingId.value) {

      const payload: UpdateComponentTypeRequest = {

        componentTypeNameTh: form.componentTypeNameTh.trim(),

        isCopyAllowed: form.isCopyAllowed,

        isFreeElective: form.isFreeElective,

      }



      await componentTypeService.update(editingId.value, payload)



      const currentOrder = allComponentTypes.value.find(

        (item) => item.componentTypeId === editingId.value,

      )?.sortOrder



      if (currentOrder !== selectedOrder.value) {

        await componentTypeService.reorder(editingId.value, selectedOrder.value)

      }

    } else {

      await componentTypeService.create({

        ...form,

        componentTypeNameTh: form.componentTypeNameTh.trim(),

      })

    }



    isFormOpen.value = false

    resetForm()

    await loadComponentTypes()

  } catch (error) {

    errorMessage.value = getApiErrorMessage(error, 'บันทึกข้อมูลไม่สำเร็จ')

  } finally {

    saving.value = false

  }

}



const deleteComponentType = async (id: number) => {

  const confirmed = await confirm('ต้องการลบหมวดวิชานี้หรือไม่?')

  if (!confirmed) return



  try {

    await componentTypeService.remove(id)

    await loadComponentTypes()

  } catch {

    errorMessage.value =

      'ลบข้อมูลไม่สำเร็จ อาจมีโครงสร้างหลักสูตรใช้งานหมวดวิชานี้อยู่'

  }

}



const manageGroupTypes = (componentTypeId: number) =>

  router.push(`/component-types/${componentTypeId}/group-types`)



useAutoFilter(search, loadComponentTypes)

onMounted(loadComponentTypes)

</script>



<template>

  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900">

    <!-- Header: ใช้ pattern เดียวกับหน้าจัดการผู้ใช้งานและสิทธิ์ -->

    <header class="flex flex-wrap items-center justify-between gap-4">

      <div>

        <p class="mb-1 text-base font-semibold text-blue-700">

          โครงสร้างหลักสูตร

        </p>



        <h1 class="m-0 text-2xl font-bold tracking-tight text-slate-900">

          จัดการหมวดวิชา

        </h1>



        <p class="mt-1.5 text-base text-slate-500">

          จัดการประเภทหมวดวิชา ลำดับ และการใช้งานในโครงสร้างหลักสูตร

        </p>

      </div>



      <button

        class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"

        type="button"

        @click="openCreateForm"

      >

        เพิ่มหมวดวิชา

      </button>

    </header>



    <!-- Modal -->

    <Teleport to="body">

      <div

        v-if="isFormOpen"

        class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm"

        @mousedown.self="closeForm"

      >

        <form

          class="w-full max-w-2xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"

          @submit.prevent="submitForm"

        >

          <header class="flex items-start justify-between gap-4 border-b border-slate-100 px-6 py-5">

            <div>

              <h2 class="m-0 text-xl font-bold text-slate-900">

                {{ editingId ? 'แก้ไขหมวดวิชา' : 'เพิ่มหมวดวิชา' }}

              </h2>



              <p class="mt-1 text-base text-slate-500">

                กำหนดชื่อ ลำดับ และประเภทการคัดลอกของหมวดวิชา

              </p>

            </div>



            <button

              class="inline-flex min-h-11 items-center justify-center rounded-xl bg-transparent px-4 text-base font-medium text-slate-600 transition hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-50"

              type="button"

              :disabled="saving"

              @click="closeForm"

            >

              ปิด

            </button>

          </header>



          <div class="grid gap-4 px-6 py-5 md:grid-cols-2">

            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">

              ชื่อหมวดวิชา <span class="text-red-600">*</span>



              <!-- ปล่อย border / padding / font ให้ Global CSS ของระบบ -->

              <input

                v-model="form.componentTypeNameTh"

                required

                type="text"

                placeholder="เช่น หมวดวิชาศึกษาทั่วไป"

              />

            </label>



            <label class="grid gap-1.5 text-base font-semibold text-slate-700">

              ลำดับ



              <!-- Create ให้ระบบกำหนดลำดับตามเดิม, Edit จึงเลือก reorder ได้ -->

              <select

                v-model.number="selectedOrder"

                :disabled="!editingId || saving"

              >

                <option

                  v-for="order in allComponentTypes.length"

                  :key="order"

                  :value="order"

                >

                  {{ order }}

                </option>

              </select>

            </label>



            <div class="grid gap-1.5 text-base font-semibold text-slate-700">

              <span>ประเภทการคัดลอก</span>



              <label

                class="flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border border-slate-300 bg-white px-3 font-normal text-slate-700"

              >

                <input

                  v-model="form.isCopyAllowed"

                  type="checkbox"

                  class="!h-4 !w-4 shrink-0 accent-blue-600"

                />



                <span class="text-base">อนุญาตให้คัดลอก</span>

              </label>

            </div>



            <div class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">

              <span>รูปแบบหมวดวิชา</span>

              <label class="flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border border-slate-300 bg-white px-3 font-normal text-slate-700">

                <input v-model="form.isFreeElective" type="checkbox" class="!h-4 !w-4 shrink-0 accent-blue-600" />

                <span class="text-base">หมวดวิชาเลือกเสรี</span>

              </label>

              <p class="m-0 text-sm font-normal text-slate-500">หมวดนี้ไม่ต้องกำหนดรายวิชาล่วงหน้า นักศึกษาสามารถเลือกตามเงื่อนไขของหลักสูตร</p>

            </div>

          </div>



          <footer class="flex justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4">

            <button

              class="inline-flex min-h-11 shrink-0 items-center justify-center whitespace-nowrap rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"

              type="button"

              :disabled="saving"

              @click="closeForm"

            >

              ยกเลิก

            </button>



            <button

              class="inline-flex min-h-11 min-w-28 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"

              type="submit"

              :disabled="saving"

            >

              {{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}

            </button>

          </footer>

        </form>

      </div>

    </Teleport>



    <!-- Search: ใช้ pattern เดียวกับหน้า User -->

    <div class="flex flex-wrap gap-3 rounded-xl border border-blue-200 bg-blue-50/70 p-4 shadow-sm">

      <!-- เหลือเฉพาะ layout class เพื่อไม่ override Global CSS -->

      <input

        v-model="search"

        class="min-h-11 min-w-0 flex-1 rounded-xl border border-slate-300 bg-white px-3 text-base text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"

        type="search"

        placeholder="ค้นหาชื่อหมวดวิชา"

        @keyup.enter="loadComponentTypes"

      />



      <button

        class="inline-flex min-h-11 shrink-0 items-center justify-center whitespace-nowrap rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"

        type="button"

        :disabled="loading"

        @click="loadComponentTypes"

      >

        ค้นหา

      </button>

    </div>



    <!-- Table: ไม่กำหนด th ซ้ำ เพื่อรับ Global CSS ของระบบ -->

    <div class="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">

      <table class="w-full min-w-[1050px] table-fixed border-collapse text-left">

        <thead>
          <tr>
            <th class="w-[34%] px-4 py-3 text-left">ชื่อหมวดวิชา</th>
            <th class="w-[10%] px-4 py-3 text-center">ลำดับ</th>
            <th class="w-[16%] px-4 py-3 text-center">ประเภทการคัดลอก</th>
            <th class="w-[14%] px-4 py-3 text-center">รูปแบบหมวด</th>
            <th class="w-[26%] px-4 py-3 !text-right">จัดการ</th>
          </tr>
        </thead>



        <tbody>

          <tr

            v-for="item in componentTypes"

            :key="item.componentTypeId"

            class="border-t border-slate-100 hover:bg-blue-50/40"

          >

            <td class="px-4 py-3 align-middle text-left">

              <strong>{{ item.componentTypeNameTh }}</strong>

            </td>

            <td class="px-4 py-3 text-center align-middle">

              <span class="inline-flex min-w-8 items-center justify-center rounded-lg bg-slate-100 px-2.5 py-1 text-base font-medium text-slate-700">

                {{ item.sortOrder }}

              </span>

            </td>

                        <td class="px-4 py-3 text-center align-middle">

              <span

                class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold"

                :class="

                  item.isCopyAllowed

                    ? 'bg-green-100 text-green-700'

                    : 'bg-slate-100 text-slate-600'

                "

              >

                {{ item.isCopyAllowed ? 'อนุญาต' : 'ไม่อนุญาต' }}

              </span>

            </td>

            <td class="px-4 py-3 text-center align-middle">

              <span class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold" :class="item.isFreeElective ? 'bg-violet-100 text-violet-700' : 'bg-slate-100 text-slate-600'">

                {{ item.isFreeElective ? 'เลือกเสรี' : 'ปกติ' }}

              </span>

            </td>











            <td class="px-4 py-3 text-right align-middle">

              <div class="flex items-center justify-end gap-2 whitespace-nowrap">

                <button

                  class="inline-flex min-h-11 shrink-0 items-center justify-center whitespace-nowrap rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"

                  type="button"

                  @click="manageGroupTypes(item.componentTypeId)"

                >

                  จัดการกลุ่มวิชา

                </button>



                <button

                  class="inline-flex min-h-11 shrink-0 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-semibold text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"

                  type="button"

                  @click="openEditForm(item)"

                >

                  แก้ไข

                </button>



                <button

                  class="inline-flex min-h-11 shrink-0 items-center justify-center rounded-xl bg-red-600 px-4 text-base font-semibold text-white transition hover:bg-red-700 disabled:cursor-not-allowed disabled:opacity-50"

                  type="button"

                  @click="deleteComponentType(item.componentTypeId)"

                >

                  ลบ

                </button>

              </div>

            </td>

          </tr>



          <tr v-if="loading">

            <td colspan="5" class="px-4 py-8 text-center text-slate-500">

              กำลังโหลดข้อมูล...

            </td>

          </tr>



          <tr v-else-if="!componentTypes.length">

            <td colspan="5" class="px-4 py-8 text-center text-slate-500">

              ไม่พบข้อมูลหมวดวิชา

            </td>

          </tr>

        </tbody>

      </table>

    </div>

  </section>

</template>
