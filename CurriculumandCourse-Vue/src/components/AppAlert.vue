<script setup lang="ts">
import { AlertCircle, CheckCircle2, Info, X } from 'lucide-vue-next'
import { useAppAlert } from '@/composables/useAppAlert'

const { messages, dismiss } = useAppAlert()
</script>

<template>
  <div class="fixed right-4 top-4 z-[110] grid w-[min(420px,calc(100vw-32px))] gap-2.5 sm:right-6 sm:top-6" aria-live="polite" aria-atomic="false">
    <div v-for="message in messages" :key="message.id"
      class="flex items-start gap-3 rounded-xl border bg-white px-4 py-3.5 text-base shadow-[0_12px_30px_#0f172a22]"
      :class="{ 'border-emerald-200': message.type === 'success', 'border-red-200': message.type === 'error', 'border-blue-200': message.type === 'info' }"
      :role="message.type === 'error' ? 'alert' : 'status'">
      <CheckCircle2 v-if="message.type === 'success'" class="mt-0.5 shrink-0 text-emerald-700" :size="19" aria-hidden="true" />
      <AlertCircle v-else-if="message.type === 'error'" class="mt-0.5 shrink-0 text-red-700" :size="19" aria-hidden="true" />
      <Info v-else class="mt-0.5 shrink-0 text-blue-700" :size="19" aria-hidden="true" />
      <span class="min-w-0 flex-1 text-slate-800">{{ message.message }}</span>
      <button class="grid size-8 shrink-0 place-items-center rounded-md text-slate-500 transition hover:bg-slate-100 hover:text-slate-900" type="button"
        aria-label="ปิดข้อความแจ้งเตือน" title="ปิด" @click="dismiss(message.id)">
        <X :size="17" aria-hidden="true" />
      </button>
    </div>
  </div>
</template>
