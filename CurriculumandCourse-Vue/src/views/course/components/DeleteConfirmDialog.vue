<script setup lang="ts">
defineProps<{
  open: boolean
  title: string
  message: string
  warning?: string
  busy: boolean
}>()

const emit = defineEmits<{
  close: []
  confirm: []
}>()
</script>

<template>
  <Teleport to="body">
    <div v-if="open" class="fixed inset-0 z-[90] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm" @mousedown.self="emit('close')">
      <section class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
        <h2 class="m-0 text-xl font-bold text-slate-900">{{ title }}</h2>
        <p class="mt-3 text-base leading-6 text-slate-600">{{ message }}</p>
        <p v-if="warning" class="mt-2 text-base text-red-700">{{ warning }}</p>
        <div class="mt-6 flex justify-end gap-2">
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="busy" @click="emit('close')">ยกเลิก</button>
          <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="busy" @click="emit('confirm')">{{ busy ? 'กำลังลบ...' : 'ลบ' }}</button>
        </div>
      </section>
    </div>
  </Teleport>
</template>
