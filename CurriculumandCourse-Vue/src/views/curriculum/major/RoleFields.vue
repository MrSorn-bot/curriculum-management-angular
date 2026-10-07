<script setup lang="ts">
const model = defineModel<{ roleType: string; startDate: string; remark: string }>({ required: true })
const input = 'mt-1 min-h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base outline-none focus:border-blue-400 focus:ring-2 focus:ring-blue-100'
</script>

<template>
  <fieldset class="mt-5 rounded-xl border border-slate-200 p-4">
    <legend class="px-1 text-base font-semibold">บทบาทในวิชาเอกปัจจุบัน</legend>
    <div class="grid gap-3 md:grid-cols-2">
      <label>บทบาท *<input v-model="model.roleType" :class="input" /></label>
      <label>วันที่เริ่ม<input v-model="model.startDate" :class="input" type="date" /></label>
      <label class="md:col-span-2">หมายเหตุ<input v-model="model.remark" :class="input" /></label>
    </div>
  </fieldset>
</template>
