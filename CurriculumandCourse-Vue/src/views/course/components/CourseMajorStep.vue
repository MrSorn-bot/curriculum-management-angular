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
  <section class="grid w-full min-w-0 gap-6 text-slate-900">
    <!-- Header -->
    <header class="flex flex-col gap-1 border-b border-slate-200 pb-5">
      <p class="text-sm font-semibold text-blue-600">ข้อมูลตั้งต้น</p>
      <h1 class="text-2xl font-bold tracking-tight text-slate-900">เลือกวิชาเอก / สาขา</h1>
      <p class="text-slate-500">เลือกสาขาที่ต้องการเพื่อจัดการประเภทรายวิชาและรายวิชาเฉพาะของสาขานั้น</p>
    </header>

    <!-- Search Box Filter -->
    <div class="flex flex-wrap items-center gap-4 rounded-2xl border border-blue-200/80 bg-blue-50/40 p-4 shadow-sm">
      <label class="grid w-full gap-1.5 text-sm font-semibold text-slate-700 sm:max-w-md">
        <span>ค้นหา</span>
        <div class="relative flex items-center">
          <input
            :value="props.search"
            type="search"
            placeholder="ค้นหาด้วยชื่อภาษาไทย หรือชื่อภาษาอังกฤษ..."
            class="min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3.5 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            @input="emit('update:search', ($event.target as HTMLInputElement).value)"
          />
        </div>
      </label>
    </div>

    <!-- Table Section -->
    <div class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <div v-if="loading" class="px-6 py-16 text-center text-slate-500">
        กำลังโหลดข้อมูล...
      </div>
      <div v-else-if="!items.length" class="px-6 py-16 text-center">
        <div class="mx-auto mb-3 flex h-12 w-12 items-center justify-center rounded-full bg-slate-100 text-slate-400">
          <svg class="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10" />
          </svg>
        </div>
        <p class="font-semibold text-slate-800">ยังไม่มีข้อมูลวิชาเอก / สาขา</p>
        <p class="mt-1 text-sm text-slate-500">{{ canManage ? 'เพิ่มข้อมูลสาขาได้จากเมนูจัดการข้อมูลตั้งต้น' : 'ไม่พบข้อมูลที่สามารถใช้งานได้ในขณะนี้' }}</p>
      </div>
      <div v-else class="w-full overflow-x-auto">
        <table class="w-full min-w-[760px] table-fixed border-collapse">
          <colgroup>
            <col style="width: 45%" />
            <col style="width: 35%" />
            <col style="width: 20%" />
          </colgroup>
          <thead>
            <tr class="border-b border-slate-200 bg-slate-50/70 text-left text-xs font-semibold uppercase tracking-wider text-slate-600">
              <th class="px-5 py-3.5 text-left align-middle">ชื่อภาษาไทย</th>
              <th class="px-5 py-3.5 text-left align-middle">ชื่อภาษาอังกฤษ</th>
              <th class="px-5 py-3.5 text-right align-middle">การจัดการ</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100">
            <tr
              v-for="item in items"
              :key="item.majorMasterId"
              class="cursor-pointer transition hover:bg-blue-50/50"
              @dblclick="emit('select', item.majorMasterId)"
            >
              <td class="px-5 py-4 align-middle">
                <div class="font-semibold text-slate-900">{{ item.nameTh }}</div>
                <div v-if="item.description" class="mt-0.5 line-clamp-1 text-sm text-slate-500">{{ item.description }}</div>
              </td>
              <td class="px-5 py-4 align-middle text-left text-slate-600">{{ item.nameEn || '-' }}</td>
              <td class="px-5 py-4 text-right align-middle">
                <button
                  class="inline-flex min-h-10 items-center justify-center rounded-xl bg-blue-600 px-4 text-sm font-medium text-white shadow-sm transition hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:cursor-not-allowed disabled:opacity-50"
                  type="button"
                  @click="emit('select', item.majorMasterId)"
                >
                  เลือกสาขา
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>