<script setup lang="ts">
import type { MajorMaster } from '@/models/major-master'

const props = defineProps<{
  items: MajorMaster[]
  loading: boolean
  search: string
  canManage: boolean
}>()

const emit = defineEmits<{
  'update:search': [value: string]
  select: [id: number]
}>()
</script>

<template>
  <section class="grid gap-4">
    <header class="section-heading items-end">
      <div>
        <h2 class="m-0 text-xl font-bold text-slate-900">เลือกวิชาเอก / สาขา</h2>
        <p class="mt-1 text-base text-slate-500">เลือกสาขาเพื่อจัดการประเภทรายวิชาและรายวิชาเฉพาะของสาขานั้น</p>
      </div>
    </header>

    <div class="mb-4 flex flex-wrap items-end gap-4 rounded-2xl border border-blue-200 bg-blue-50/70 p-5 shadow-sm">
      <label class="grid w-full max-w-xl gap-1.5 text-base font-semibold text-slate-700">
        ค้นหา
        <input
          :value="props.search"
          type="search"
          placeholder="ค้นหาชื่อไทย หรือชื่ออังกฤษ"
          class="w-full"
          @input="emit('update:search', ($event.target as HTMLInputElement).value)"
        />
      </label>
    </div>

    <div class="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div v-if="loading" class="px-6 py-12 text-center text-slate-500">กำลังโหลดข้อมูล...</div>
      <div v-else-if="!items.length" class="px-6 py-12 text-center">
        <p class="font-semibold text-slate-700">ยังไม่มีข้อมูลวิชาเอก / สาขา</p>
        <p class="mt-1 text-base text-slate-500">{{ canManage ? 'เพิ่มข้อมูลสาขาได้จากเมนูข้อมูลตั้งต้น' : 'ไม่พบข้อมูลที่สามารถใช้งานได้' }}</p>
      </div>
      <div v-else class="overflow-x-auto">
        <table class="w-full min-w-[760px] table-fixed border-collapse">
          <colgroup>
            <col style="width: 44%" />
            <col style="width: 36%" />
            <col style="width: 20%" />
          </colgroup>
          <thead>
            <tr>
              <th class="text-left">ชื่อภาษาไทย</th>
              <th class="text-left">ชื่อภาษาอังกฤษ</th>
              <th class="text-right">การจัดการ</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in items" :key="item.majorMasterId" class="cursor-pointer" @dblclick="emit('select', item.majorMasterId)">
              <td>
                <div class="font-semibold text-slate-900">{{ item.nameTh }}</div>
                <div v-if="item.description" class="mt-0.5 line-clamp-1 text-base text-slate-500">{{ item.description }}</div>
              </td>
              <td>{{ item.nameEn || '-' }}</td>
              <td>
                <div class="flex flex-wrap items-center justify-end gap-3">
                  <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="emit('select', item.majorMasterId)">เลือก</button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>
