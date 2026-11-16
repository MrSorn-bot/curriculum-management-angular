<script setup lang="ts">
import { computed } from 'vue'
import { resolveBackendUrl } from '@/config/apiConfig'

const props = withDefaults(defineProps<{ imagePath?: string | null; src?: string | null; name: string; size?: number }>(), { size: 40 })

const url = computed(() => props.src || resolveBackendUrl(props.imagePath))
const initial = computed(() => props.name.trim().charAt(0) || '?')
</script>

<template>
  <img v-if="url" :src="url" :alt="name" class="shrink-0 rounded-full border border-slate-200 bg-slate-100 object-cover" :style="{ width: `${size}px`, height: `${size}px` }" />
  <span v-else class="inline-flex shrink-0 items-center justify-center rounded-full bg-blue-100 font-semibold text-blue-700" :style="{ width: `${size}px`, height: `${size}px`, fontSize: `${Math.round(size * 0.4)}px` }" aria-hidden="true">{{ initial }}</span>
</template>
