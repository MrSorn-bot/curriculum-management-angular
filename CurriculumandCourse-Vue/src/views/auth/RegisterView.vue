<script setup lang="ts">
import axios from 'axios'
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = useRouter()
const authStore = useAuthStore()

const userName = ref('')
const email = ref('')
const fullName = ref('')
const phoneNumber = ref('')
const password = ref('')
const confirmPassword = ref('')
const errorMessage = ref('')

const handleRegister = async () => {
  errorMessage.value = ''

  if (password.value !== confirmPassword.value) {
    errorMessage.value = 'รหัสผ่านและการยืนยันรหัสผ่านไม่ตรงกัน'
    return
  }

  try {
    await authStore.register({
      userName: userName.value,
      email: email.value,
      fullName: fullName.value || null,
      phoneNumber: phoneNumber.value || null,
      password: password.value,
    })

    await router.replace('/browse')
  } catch (error: unknown) {
    errorMessage.value = axios.isAxiosError<{ message?: string }>(error)
      ? error.response?.data?.message ?? 'สมัครสมาชิกไม่สำเร็จ กรุณาตรวจสอบข้อมูลแล้วลองอีกครั้ง'
      : 'สมัครสมาชิกไม่สำเร็จ กรุณาลองอีกครั้ง'
  }
}
</script>

<template>
  <main class="flex min-h-screen items-center justify-center bg-slate-100 px-4 py-10">
    <section class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-xl">
      <div class="mb-6">
        <span
          class="mb-3 inline-flex rounded-full bg-blue-50 px-3 py-1 text-base font-semibold text-blue-700"
          >Curriculum &amp; Course</span
        >
        <h1 class="m-0 text-3xl font-bold text-blue-950">สมัครสมาชิก</h1>
        <p class="mt-2 text-slate-500">สร้างบัญชีเพื่อเข้าใช้งานระบบหลักสูตร</p>
      </div>

      <form class="grid gap-4" @submit.prevent="handleRegister">
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="fullName">
            ชื่อ-นามสกุล
          </label>
          <input
            id="fullName"
            v-model="fullName"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="text"
            autocomplete="name"
          />
        </div>
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="userName">
            ชื่อผู้ใช้
          </label>
          <input
            id="userName"
            v-model="userName"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="text"
            autocomplete="username"
            required
          />
        </div>
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="email">
            อีเมล
          </label>
          <input
            id="email"
            v-model="email"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="email"
            autocomplete="email"
            required
          />
        </div>
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="phoneNumber">
            เบอร์โทรศัพท์
          </label>
          <input
            id="phoneNumber"
            v-model="phoneNumber"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="tel"
            autocomplete="tel"
          />
        </div>
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="password">
            รหัสผ่าน
          </label>
          <input
            id="password"
            v-model="password"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="password"
            autocomplete="new-password"
            minlength="6"
            required
          />
          <p class="mt-1 text-sm text-slate-500">
            อย่างน้อย 6 ตัว มีตัวพิมพ์ใหญ่ ตัวพิมพ์เล็ก ตัวเลข และอักขระพิเศษ
          </p>
        </div>
        <div>
          <label class="mb-1.5 block text-base font-semibold text-slate-700" for="confirmPassword">
            ยืนยันรหัสผ่าน
          </label>
          <input
            id="confirmPassword"
            v-model="confirmPassword"
            class="w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
            type="password"
            autocomplete="new-password"
            minlength="6"
            required
          />
        </div>
        <p
          v-if="errorMessage"
          class="rounded-lg border border-red-200 bg-red-50 px-3 py-2.5 text-base text-red-700"
          role="alert"
        >
          {{ errorMessage }}
        </p>
        <button
          class="mt-1 w-full rounded-lg bg-blue-600 px-4 py-3 font-bold text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
          type="submit"
          :disabled="authStore.loading"
        >
          {{ authStore.loading ? 'กำลังสมัครสมาชิก...' : 'สมัครสมาชิก' }}
        </button>
      </form>
      <p class="mt-5 text-center text-base text-slate-600">
        มีบัญชีอยู่แล้ว?
        <RouterLink class="font-semibold text-blue-700 hover:text-blue-800" to="/login">
          เข้าสู่ระบบ
        </RouterLink>
      </p>
    </section>
  </main>
</template>