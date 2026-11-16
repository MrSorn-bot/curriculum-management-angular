<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import { BookOpen, LayoutDashboard, LogOut, Menu, UserRound, X } from 'lucide-vue-next'
import { useAuthStore } from '@/stores/auth'
import { resolveBackendUrl } from '@/config/apiConfig'

const authStore = useAuthStore()
const route = useRoute()
const router = useRouter()
const menuOpen = ref(false)

const navItems = [
  { to: '/browse', label: 'หน้าหลัก' },
  { to: '/browse/curriculums', label: 'หลักสูตร' },
  { to: '/browse/courses', label: 'รายวิชา' },
  { to: '/browse/short-courses', label: 'หลักสูตรระยะสั้น' },
  { to: '/browse/course-comparisons', label: 'เอกสารเทียบหลักสูตร' },
  { to: '/browse/lecturers', label: 'อาจารย์' },
]

const canManage = computed(() =>
  (authStore.user?.roles ?? []).some((role) => role === 'Staff' || role === 'Admin'),
)
const displayName = computed(
  () => authStore.user?.fullName || authStore.user?.userName || 'ผู้ใช้งาน',
)
const profileImageSrc = computed(() => resolveBackendUrl(authStore.user?.profileImageUrl))

const isCurrent = (path: string) =>
  path === '/browse'
    ? route.path === path
    : route.path === path || route.path.startsWith(`${path}/`)

watch(() => route.fullPath, () => {
  menuOpen.value = false
})

const logout = async () => {
  authStore.logout()
  await router.push('/login')
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-slate-50 text-slate-900">
    <header class="sticky top-0 z-40 border-b border-slate-200 bg-white/95 text-slate-900 shadow-[0_2px_12px_rgba(15,23,42,0.04)] backdrop-blur">
      <div class="mx-auto flex min-h-[76px] w-full max-w-none items-center gap-3 px-4 sm:px-6 lg:px-8 xl:px-10">
        <RouterLink to="/browse" class="flex min-w-0 shrink-0 items-center gap-3 text-slate-950">
          <span class="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-blue-800 text-white">
            <BookOpen :size="20" :stroke-width="1.8" aria-hidden="true" />
          </span>
          <span class="min-w-0">
            <strong class="block truncate text-base font-bold">ระบบจัดการหลักสูตร</strong>
            <span class="hidden text-sm text-slate-500 sm:block">คณะวิทยาศาสตร์และเทคโนโลยี</span>
          </span>
        </RouterLink>

        <nav class="ml-5 hidden min-w-0 flex-1 items-center justify-center gap-1 xl:flex" aria-label="เมนูหลัก">
          <RouterLink
            v-for="item in navItems"
            :key="item.to"
            :to="item.to"
            class="whitespace-nowrap rounded-lg px-3 py-2 text-base font-medium transition"
            :class="isCurrent(item.to) ? 'bg-blue-50 text-blue-800' : 'text-slate-600 hover:bg-slate-100 hover:text-slate-950'"
          >
            {{ item.label }}
          </RouterLink>
        </nav>

        <div class="ml-auto flex shrink-0 items-center gap-2">
          <RouterLink
            v-if="canManage"
            to="/dashboard"
            class="hidden min-h-10 items-center gap-2 rounded-lg border border-blue-200 bg-blue-50 px-3 text-base font-semibold text-blue-800 transition hover:bg-blue-100 xl:inline-flex"
          >
            <LayoutDashboard :size="17" aria-hidden="true" />
            <span>หน้าจัดการ</span>
          </RouterLink>
          <RouterLink
            to="/profile"
            class="hidden min-h-10 max-w-40 items-center gap-2 rounded-lg px-2 text-base font-medium text-slate-700 hover:bg-slate-100 xl:inline-flex"
          >
            <img v-if="profileImageSrc" :src="profileImageSrc" alt="" class="h-7 w-7 shrink-0 rounded-full object-cover" />
            <UserRound v-else :size="17" class="shrink-0 text-slate-500" aria-hidden="true" />
            <span class="truncate">{{ displayName }}</span>
          </RouterLink>
          <button
            class="inline-flex min-h-10 items-center gap-2 rounded-lg border border-slate-200 px-3 text-base font-medium text-slate-700 transition hover:bg-slate-50 xl:hidden"
            type="button"
            :aria-expanded="menuOpen"
            aria-controls="browse-mobile-menu"
            :aria-label="menuOpen ? 'ปิดเมนู' : 'เปิดเมนู'"
            @click="menuOpen = !menuOpen"
          >
            <X v-if="menuOpen" :size="18" aria-hidden="true" />
            <Menu v-else :size="18" aria-hidden="true" />
            <span class="hidden sm:inline">เมนู</span>
          </button>
          <button
            class="hidden min-h-10 items-center gap-2 rounded-lg px-3 text-base font-medium text-slate-600 transition hover:bg-slate-100 hover:text-slate-900 xl:inline-flex"
            type="button"
            @click="logout"
          >
            <LogOut :size="17" aria-hidden="true" />
            <span>ออกจากระบบ</span>
          </button>
        </div>
      </div>

      <nav
        v-if="menuOpen"
        id="browse-mobile-menu"
        class="mx-auto grid w-full max-w-none gap-1 border-t border-slate-100 bg-white px-4 py-3 sm:px-6 lg:px-8 xl:hidden"
        aria-label="เมนูหลัก"
      >
        <RouterLink
          v-for="item in navItems"
          :key="item.to"
          :to="item.to"
          class="rounded-lg px-3 py-2.5 text-base font-medium transition"
          :class="isCurrent(item.to) ? 'bg-blue-50 text-blue-800' : 'text-slate-600 hover:bg-slate-100'"
        >
          {{ item.label }}
        </RouterLink>
        <RouterLink v-if="canManage" to="/dashboard" class="rounded-lg px-3 py-2.5 font-medium text-blue-800 hover:bg-blue-50">
          หน้าจัดการ
        </RouterLink>
        <RouterLink to="/profile" class="rounded-lg px-3 py-2.5 font-medium text-slate-700 hover:bg-slate-100">
          {{ displayName }}
        </RouterLink>
        <button class="rounded-lg px-3 py-2.5 text-left font-medium text-slate-600 hover:bg-slate-100" type="button" @click="logout">
          ออกจากระบบ
        </button>
      </nav>
    </header>

    <main class="mx-auto w-full max-w-none min-w-0 flex-1 px-4 py-6 sm:px-6 sm:py-8 lg:px-8">
      <RouterView />
    </main>

    <footer class="border-t border-slate-200 bg-white">
      <div class="mx-auto flex w-full max-w-none flex-col gap-1 px-4 py-4 text-sm text-slate-500 sm:px-6 lg:flex-row lg:items-center lg:justify-between lg:px-8 xl:px-10">
        <span>ระบบข้อมูลหลักสูตรและรายวิชา</span>
        <span>คณะวิทยาศาสตร์และเทคโนโลยี มหาวิทยาลัยราชภัฏกาญจนบุรี</span>
      </div>
    </footer>
  </div>
</template>