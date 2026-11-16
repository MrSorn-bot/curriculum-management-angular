<script setup lang="ts">
import { RouterView } from 'vue-router'
import AppAlert from '@/components/AppAlert.vue'
import AppConfirm from '@/components/AppConfirm.vue'
</script>

<template>
  <div class="min-h-screen bg-slate-50 text-slate-900">
    <RouterView />
  </div>
  <AppAlert />
  <AppConfirm />
</template>
