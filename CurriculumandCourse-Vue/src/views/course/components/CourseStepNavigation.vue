<script setup lang="ts">
defineProps<{
  step: 1 | 2 | 3
  masterName?: string | null
  categoryName?: string | null
}>()

const emit = defineEmits<{
  goMajor: []
  goCategory: []
}>()
</script>

<template>
  <nav class="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm px-5 py-4" aria-label="ขั้นตอนการจัดการรายวิชา">
    <ol class="grid gap-3 lg:grid-cols-3 lg:gap-0">
      <li class="relative lg:pr-8">
        <button type="button" class="group flex w-full items-center gap-3 text-left" @click="emit('goMajor')">
          <span
            class="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-base font-bold"
            :class="step === 1 ? 'bg-blue-600 text-white' : 'bg-blue-50 text-blue-700 ring-1 ring-blue-200'"
          >1</span>
          <span class="min-w-0">
            <strong class="block text-base font-semibold text-slate-900">วิชาเอก / สาขา</strong>
            <small class="block truncate text-slate-500">{{ masterName || 'เลือกสาขา' }}</small>
          </span>
        </button>
        <span class="absolute right-0 top-1/2 hidden h-px w-7 -translate-y-1/2 bg-slate-200 lg:block" />
      </li>

      <li class="relative lg:px-8">
        <button
          type="button"
          class="group flex w-full items-center gap-3 text-left disabled:cursor-not-allowed disabled:opacity-50"
          :disabled="!masterName"
          @click="emit('goCategory')"
        >
          <span
            class="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-base font-bold"
            :class="step === 2 ? 'bg-blue-600 text-white' : masterName ? 'bg-blue-50 text-blue-700 ring-1 ring-blue-200' : 'bg-slate-100 text-slate-400'"
          >2</span>
          <span class="min-w-0">
            <strong class="block text-base font-semibold text-slate-900">ประเภทรายวิชา</strong>
            <small class="block truncate text-slate-500">{{ categoryName || (masterName ? 'เลือกประเภท' : 'เลือกสาขาก่อน') }}</small>
          </span>
        </button>
        <span class="absolute right-0 top-1/2 hidden h-px w-7 -translate-y-1/2 bg-slate-200 lg:block" />
      </li>

      <li class="lg:pl-8">
        <div class="flex items-center gap-3">
          <span
            class="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-base font-bold"
            :class="step === 3 ? 'bg-blue-600 text-white' : 'bg-slate-100 text-slate-400'"
          >3</span>
          <span class="min-w-0">
            <strong class="block text-base font-semibold text-slate-900">รายวิชา</strong>
            <small class="block text-slate-500">{{ step === 3 ? 'จัดการรายการรายวิชา' : 'เลือกประเภทก่อน' }}</small>
          </span>
        </div>
      </li>
    </ol>
  </nav>
</template>
