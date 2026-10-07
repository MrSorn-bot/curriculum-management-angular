<script setup lang="ts">
import type { MajorMaster } from '@/models/major-master'
import type { CourseCategory } from '@/models/course-category'

const props = defineProps<{
  master: MajorMaster
  items: CourseCategory[]
  loading: boolean
  canManage: boolean
}>()

const emit = defineEmits<{
  select: [id: number]
  create: []
  edit: [item: CourseCategory]
  delete: [item: CourseCategory]
  reorder: [item: CourseCategory, newOrder: number]
}>()

const statusLabel = (value: string) => value === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน'
</script>

<template>
  <section class="grid gap-4">
    <header class="section-heading items-end">
      <div>
        <p class="mb-1 text-base font-semibold text-blue-700">{{ master.nameTh }}</p>
        <h2 class="m-0 text-xl font-bold text-slate-900">ประเภทรายวิชา</h2>
        <p class="mt-1 text-base text-slate-500">ประเภทเหล่านี้เป็นข้อมูลเฉพาะของสาขาที่เลือก</p>
      </div>
      <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('create')">+ เพิ่มประเภท</button>
    </header>

    <div class="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div v-if="loading" class="px-6 py-12 text-center text-slate-500">กำลังโหลดประเภท...</div>
      <div v-else-if="!items.length" class="px-6 py-12 text-center">
        <p class="font-semibold text-slate-700">ยังไม่มีประเภทรายวิชาสำหรับสาขานี้</p>
        <p class="mt-1 text-base text-slate-500">{{ canManage ? 'เพิ่มประเภทก่อนจึงจะสามารถเพิ่มรายวิชาได้' : 'ยังไม่มีประเภทรายวิชาในสาขานี้' }}</p>
        <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 mt-4" type="button" @click="emit('create')">+ เพิ่มประเภท</button>
      </div>
      <div v-else class="overflow-x-auto">
        <table class="w-full min-w-[960px] table-fixed border-collapse">
          <colgroup>
            <col style="width: 8%" />
            <col style="width: 28%" />
            <col style="width: 22%" />
            <col style="width: 12%" />
            <col style="width: 30%" />
          </colgroup>
          <thead>
            <tr>
              <th class="w-20">ลำดับ</th>
              <th>ชื่อประเภทภาษาไทย</th>
              <th>ชื่อประเภทภาษาอังกฤษ</th>
              <th class="w-28">สถานะ</th>
              <th class="w-[320px] text-right">{{ canManage ? 'การจัดการ' : 'รายละเอียด' }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in items" :key="item.courseCategoryId">
              <td>
                <select v-if="canManage" :value="item.sortOrder" @change="emit('reorder', item, Number(($event.target as HTMLSelectElement).value))">
                  <option v-for="order in items.length" :key="order" :value="order">{{ order }}</option>
                </select>
                <span v-else>{{ item.sortOrder }}</span>
              </td>
              <td>
                <div class="font-semibold text-slate-900">{{ item.nameTh }}</div>
                <div v-if="item.description" class="mt-0.5 line-clamp-1 text-base text-slate-500">{{ item.description }}</div>
              </td>
              <td>{{ item.nameEn || '-' }}</td>
              <td><span :class="item.status === 'ACTIVE' ? 'status' : 'inactive'">{{ statusLabel(item.status) }}</span></td>
              <td>
                <div class="flex flex-wrap items-center justify-end gap-3">
                  <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('select', item.courseCategoryId)">ดูรายวิชา</button>
                  <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('edit', item)">แก้ไข</button>
                  <button v-if="canManage" class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('delete', item)">ลบ</button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>
