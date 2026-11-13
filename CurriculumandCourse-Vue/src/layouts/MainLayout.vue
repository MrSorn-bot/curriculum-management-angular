<script setup lang="ts">

import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'

import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'

import { useAuthStore } from '@/stores/auth'

import { resolveBackendUrl } from '@/config/apiConfig'

interface NavigationItem {

  label: string

  to: string

  routeNames: string[]

  adminOnly?: boolean

}

interface NavigationGroup {

  label: string

  adminOnly?: boolean

  items: NavigationItem[]

}

const authStore = useAuthStore()

const router = useRouter()

const route = useRoute()

const sidebarOpen = ref(false)

const hideSidebar = computed(() => route.meta.hideSidebar === true)

const displayName = computed(

  () => authStore.user?.fullName || authStore.user?.userName || 'ผู้ใช้งาน',

)

const roleText = computed(() => (authStore.user?.roles ?? []).join(', ') || '-')

const avatarInitial = computed(() => displayName.value.trim().charAt(0).toUpperCase() || 'U')

const profileImageSrc = computed(() => resolveBackendUrl(authStore.user?.profileImageUrl))

const canManage = computed(() =>

  (authStore.user?.roles ?? []).some((role) => role === 'Staff' || role === 'Admin'),

)

const isAdmin = computed(() => authStore.user?.roles?.includes('Admin') ?? false)

const navigationGroups = computed<NavigationGroup[]>(() => [

  {

    label: 'ภาพรวม',

    items: [{ label: 'หน้าหลัก', to: '/dashboard', routeNames: ['dashboard'] }],

  },

  {

    label: 'การจัดการหลักสูตร',

    items: [

      {

        label: 'จัดการหลักสูตร',

        to: '/curriculums',

        routeNames: [

          'curriculums',

          'majors',

          'major-create',

          'major-edit',

          'curriculum-majors',

          'curriculum-major-create',

          'component-groups',

          'component-group-create',

          'component-group-edit',

          'component-groups-sync',

          'major-component-types',

          'major-component-type-groups',

          'major-component-groups',

          'major-component-group-create',

          'component-courses',

          'component-course-create',

          'component-group-courses',

          'component-group-course-create',

        ],

      },

    ],

  },

  {

    label: 'การจัดการรายวิชา',

    items: [

      {

        label: 'เพิ่มรายวิชา',

        to: '/courses',

        routeNames: ['courses', 'course-create', 'course-edit'],

      },

      {

        label: 'การขอรหัสวิชา',

        to: '/course-code-requests',

        routeNames: ['course-code-requests'],

      },

      {

        label: 'ตรวจสอบข้อมูลซ้ำหรือคล้ายคลึง',

        to: '/similarity-check',

        routeNames: ['similarity-check'],

      },

    ],

  },

  {

    label: 'การจัดการการเทียบ',

    items: [

      {

        label: 'เอกสารเทียบหลักสูตร',

        to: '/curriculum-transfers',

        routeNames: ['curriculum-transfers'],

      }, 

      {

        label: 'จัดการคลังหน่วยกิตระยะสั้น',

        to: '/short-course-transfers',

        routeNames: ['short-course-transfers', 'short-course-transfer-detail'],

      },

    ],

  },

  {

    label: 'ข้อมูลตั้งต้น',

    items: [

      {

        label: 'เพิ่มวิชาเอก / สาขา',

        to: '/major-masters',

        routeNames: ['major-masters'],

      },

      {

        label: 'เพิ่มหมวดวิชา',

        to: '/component-types',

        routeNames: ['component-types', 'group-types', 'component-type-group-types'],

        adminOnly: true,

      },

    ],

  },

  {

    label: 'ผู้ดูแลระบบ',

    adminOnly: true,

    items: [{ label: 'ผู้ใช้งานและสิทธิ์', to: '/admin/users', routeNames: ['admin-users'] }],

  },

])

const visibleGroups = computed(() => {

  if (!canManage.value) return []

  return navigationGroups.value

    .filter((group) => !group.adminOnly || isAdmin.value)

    .map((group) => ({

      ...group,

      items: group.items.filter((item) => !item.adminOnly || isAdmin.value),

    }))

    .filter((group) => group.items.length > 0)

})

const isRouteActive = (item: NavigationItem) =>

  typeof route.name === 'string' && item.routeNames.includes(route.name)

const closeSidebar = () => {

  sidebarOpen.value = false

}

const handleKeydown = (event: KeyboardEvent) => {

  if (event.key === 'Escape') closeSidebar()

}

watch(() => route.fullPath, closeSidebar)

watch(sidebarOpen, (open) => {

  document.body.style.overflow = open ? 'hidden' : ''

})

onMounted(() => window.addEventListener('keydown', handleKeydown))

onBeforeUnmount(() => {

  window.removeEventListener('keydown', handleKeydown)

  document.body.style.overflow = ''

})

const logout = async () => {

  closeSidebar()

  authStore.logout()

  await router.push('/login')

}

</script>

<template>

  <div class="min-h-screen w-full bg-slate-50 lg:flex">

    <Transition

      enter-active-class="transition-opacity duration-200"

      enter-from-class="opacity-0"

      leave-active-class="transition-opacity duration-200"

      leave-to-class="opacity-0"

    >

      <button

        v-if="sidebarOpen && !hideSidebar"

        type="button"

        class="fixed inset-0 z-40 bg-slate-950/40 lg:hidden"

        aria-label="ปิดเมนู"

        @click="closeSidebar"

      />

    </Transition>

    <aside

      v-if="!hideSidebar"

      id="management-navigation"

      class="fixed inset-y-0 left-0 z-50 flex h-dvh w-[280px] -translate-x-full flex-col border-r border-blue-950/30 bg-[#17345f] text-white shadow-xl transition-transform duration-200 ease-out lg:sticky lg:top-0 lg:z-20 lg:h-screen lg:w-[252px] lg:min-w-[252px] lg:translate-x-0 lg:shadow-none"

      :class="sidebarOpen ? 'translate-x-0' : '-translate-x-full lg:translate-x-0'"

    >

      <div class="flex h-16 shrink-0 items-center gap-3 border-b border-blue-200/15 px-5">

        <RouterLink

          to="/dashboard"

          class="min-w-0 rounded-md outline-none focus-visible:ring-2 focus-visible:ring-blue-300"

          @click="closeSidebar"

        >

          <span class="block truncate text-base font-bold leading-tight text-white"

            >Curriculum</span

          >

          <span class="mt-0.5 block truncate text-base text-blue-100/80">Course Management</span>

        </RouterLink>

        <button

          type="button"

          class="ml-auto inline-flex h-9 items-center justify-center rounded-lg px-3 text-base font-semibold text-blue-100 transition hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-300 lg:hidden"

          aria-label="ปิดเมนู"

          @click="closeSidebar"

        >

               ปิด

        </button>

      </div>

      <nav class="min-h-0 flex-1 space-y-3 overflow-y-auto px-3 py-5" aria-label="เมนูจัดการระบบ">

        <section v-for="group in visibleGroups" :key="group.label">

          <div class="space-y-1">

            <RouterLink

              v-for="item in group.items"

              :key="item.to"

              :to="item.to"

              class="relative flex min-h-11 items-center rounded-xl px-3 py-2.5 text-base font-medium text-slate-100 transition hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-300"

              :class="isRouteActive(item) ? 'bg-blue-600 font-semibold text-white shadow-sm' : ''"

              :aria-current="isRouteActive(item) ? 'page' : undefined"

              @click="closeSidebar"

            >

              <span

                v-if="isRouteActive(item)"

                class="absolute inset-y-2 left-0 w-1 rounded-r-full bg-blue-200"

                aria-hidden="true"

              />

                     <span class="min-w-0 leading-snug">{{ item.label }}</span>

            </RouterLink>

          </div>

        </section>

        <section v-if="canManage">

          <RouterLink

            to="/browse"

            class="flex min-h-11 items-center rounded-xl border border-white/10 bg-white/[0.04] px-3 py-2.5 text-base font-medium text-slate-100 transition hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-300"

            @click="closeSidebar"

          >

                  <span class="min-w-0 flex-1">ดูหน้าฝั่งผู้ใช้</span>

          </RouterLink>

        </section>

      </nav>

      <div class="shrink-0 border-t border-blue-200/15 p-3">

        <div class="rounded-xl border border-blue-200/15 bg-blue-950/15 p-3">

          <div class="flex min-w-0 items-center gap-3">

            <img

              v-if="profileImageSrc"

              :src="profileImageSrc"

              :alt="displayName"

              class="h-9 w-9 shrink-0 rounded-full object-cover"

            />

            <div

              v-else

              class="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-blue-300/20 text-base font-bold text-blue-100"

            >

                     {{ avatarInitial }}

            </div>

            <RouterLink

              to="/profile"

              class="group min-w-0 flex-1 rounded-md outline-none focus-visible:ring-2 focus-visible:ring-blue-300"

              title="ข้อมูลส่วนตัว"

              @click="closeSidebar"

            >

              <div class="truncate text-base font-semibold text-white group-hover:text-blue-100">

                        {{ displayName }}

              </div>

              <div class="mt-0.5 truncate text-base text-blue-100/75 group-hover:text-blue-100/80">

                        {{ roleText }} · ข้อมูลส่วนตัว

              </div>

            </RouterLink>

            <button

              type="button"

              class="inline-flex h-8 shrink-0 items-center justify-center rounded-lg px-2.5 text-base font-semibold text-blue-100/80 transition hover:bg-red-400/10 hover:text-red-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-red-300"

              aria-label="ออกจากระบบ"

              title="ออกจากระบบ"

              @click="logout"

            >

                     ออกจากระบบ

            </button>

          </div>

        </div>

      </div>

    </aside>

    <main class="min-h-screen min-w-0 flex-1 bg-slate-50">

      <header

        v-if="!hideSidebar"

        class="sticky top-0 z-30 flex h-16 items-center border-b border-slate-200 bg-white/90 px-4 backdrop-blur-xl sm:px-6 lg:px-8"

      >

        <button

          type="button"

          class="mr-3 inline-flex h-10 shrink-0 items-center justify-center rounded-lg border border-slate-200 bg-white px-3 text-base font-semibold text-slate-700 transition hover:bg-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-200 lg:hidden"

          aria-label="เปิดเมนู"

          aria-controls="management-navigation"

          :aria-expanded="sidebarOpen"

          @click="sidebarOpen = true"

        >

               เมนู

        </button>

        <div class="min-w-0 flex-1">

          <div class="truncate text-base font-semibold text-slate-900">

                  ระบบบริหารหลักสูตรและรายวิชา

          </div>

          <div class="hidden truncate text-base text-slate-400 sm:block">

                  Curriculum &amp; Course Management

          </div>

        </div>

        <div class="ml-4 flex min-w-0 items-center gap-3">

          <RouterLink

            to="/profile"

            class="hidden min-w-0 rounded-lg px-2 py-1 text-right transition hover:bg-slate-50 sm:block"

            title="ข้อมูลส่วนตัว"

          >

            <div class="max-w-48 truncate text-base font-semibold text-slate-800">

                     {{ displayName }}

            </div>

            <div class="mt-0.5 text-base text-slate-400">{{ roleText }}</div>

          </RouterLink>

          <button

            type="button"

            class="inline-flex h-9 items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 text-base font-medium text-slate-600 transition hover:border-red-200 hover:bg-red-50 hover:text-red-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-red-200"

            @click="logout"

          >

                  <span>ออกจากระบบ</span>

          </button>

        </div>

      </header>

      <section

        class="app-content w-full min-w-0 max-w-none"

        :class="hideSidebar ? 'p-0' : 'px-5 py-6 sm:px-6 lg:px-8 lg:py-8'"

      >

        <RouterView />

      </section>

    </main>

  </div>

</template>
