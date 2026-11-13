<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { TriangleAlert } from 'lucide-vue-next'
import { useAppConfirm } from '@/composables/useAppConfirm'

const { request, settle } = useAppConfirm()
const cancelButton = ref<HTMLButtonElement | null>(null)

const handleKeydown = (event: KeyboardEvent) => {
  if (event.key === 'Escape' && request.value) {
    settle(request.value.id, false)
  }
}

watch(request, async (current) => {
  if (!current) return
  await nextTick()
  cancelButton.value?.focus()
})

onMounted(() => window.addEventListener('keydown', handleKeydown))
onBeforeUnmount(() => window.removeEventListener('keydown', handleKeydown))
</script>

<template>
  <Teleport to="body">
    <div
      v-if="request"
      class="fixed inset-0 z-[120] grid place-items-center bg-slate-950/45 p-4 backdrop-blur-sm"
      @mousedown.self="settle(request.id, false)"
    >
      <section
        aria-modal="true"
        class="w-full max-w-md rounded-xl border border-slate-200 bg-white p-6 shadow-2xl"
        role="dialog"
        :aria-labelledby="`app-confirm-title-${request.id}`"
        :aria-describedby="`app-confirm-message-${request.id}`"
      >
        <div class="flex items-start gap-4">
          <span
            class="grid size-11 shrink-0 place-items-center rounded-full"
            :class="request.tone === 'danger' ? 'bg-red-50 text-red-700' : 'bg-blue-50 text-blue-700'"
          >
            <TriangleAlert :size="21" aria-hidden="true" />
          </span>
          <div class="min-w-0 pt-1">
            <h2 :id="`app-confirm-title-${request.id}`" class="m-0 text-lg font-bold text-slate-900">
              {{ request.title }}
            </h2>
            <p :id="`app-confirm-message-${request.id}`" class="mb-0 mt-2 whitespace-pre-line text-base leading-6 text-slate-600">
              {{ request.message }}
            </p>
          </div>
        </div>
        <footer class="mt-6 flex flex-wrap justify-end gap-2">
          <button
            ref="cancelButton"
            class="inline-flex min-h-11 items-center justify-center rounded-lg border border-slate-300 bg-white px-4 text-base font-semibold text-slate-700 transition hover:bg-slate-50"
            type="button"
            @click="settle(request.id, false)"
          >
            {{ request.cancelText }}
          </button>
          <button
            class="inline-flex min-h-11 items-center justify-center rounded-lg px-4 text-base font-semibold text-white transition disabled:opacity-60"
            :class="request.tone === 'danger' ? 'bg-red-700 hover:bg-red-800' : 'bg-blue-700 hover:bg-blue-800'"
            type="button"
            @click="settle(request.id, true)"
          >
            {{ request.confirmText }}
          </button>
        </footer>
      </section>
    </div>
  </Teleport>
</template>