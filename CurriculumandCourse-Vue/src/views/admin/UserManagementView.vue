<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { userService } from '@/services/userService'
import { useAppConfirm } from '@/composables/useAppConfirm'
import type { UserRole } from '@/models/auth'
import type { SystemUser } from '@/models/user'

const roles: UserRole[] = ['User', 'Staff', 'Admin']
const { confirm } = useAppConfirm()
const users = ref<SystemUser[]>([])
const search = ref('')
const loading = ref(false)
const saving = ref(false)
const error = ref('')
const createOpen = ref(false)
const selectedRoles = reactive<Record<string, UserRole>>({})
const form = reactive({
  userName: '',
  email: '',
  password: '',
  fullName: '',
  phoneNumber: '',
  role: 'User' as UserRole,
})

const resetCreateForm = () => {
  Object.assign(form, {
    userName: '',
    email: '',
    password: '',
    fullName: '',
    phoneNumber: '',
    role: 'User' as UserRole,
  })
}

const openCreate = () => {
  resetCreateForm()
  error.value = ''
  createOpen.value = true
}

const closeCreate = () => {
  if (saving.value) return
  createOpen.value = false
  resetCreateForm()
}

const load = async () => {
  loading.value = true
  error.value = ''
  try {
    const response = await userService.getAll({
      search: search.value.trim() || null,
      pageIndex: 1,
      pageSize: 100,
    })
    users.value = response.data.data
    for (const user of users.value) {
      selectedRoles[user.id] = (user.roles[0] as UserRole | undefined) ?? 'User'
    }
  } catch {
    error.value = 'ไม่สามารถโหลดข้อมูลผู้ใช้งานได้'
  } finally {
    loading.value = false
  }
}

const createUser = async () => {
  saving.value = true
  error.value = ''
  try {
    await userService.create({
      userName: form.userName.trim(),
      email: form.email.trim(),
      password: form.password,
      fullName: form.fullName.trim() || null,
      phoneNumber: form.phoneNumber.trim() || null,
      role: form.role,
    })
    resetCreateForm()
    createOpen.value = false
    await load()
  } catch {
    error.value = 'สร้างผู้ใช้งานไม่สำเร็จ กรุณาตรวจสอบชื่อผู้ใช้ อีเมล และรหัสผ่าน'
  } finally {
    saving.value = false
  }
}

const saveRole = async (user: SystemUser) => {
  saving.value = true
  error.value = ''
  try {
    await userService.updateRole(user.id, selectedRoles[user.id] ?? 'User')
    await load()
  } catch {
    error.value = 'เปลี่ยนสิทธิ์ผู้ใช้งานไม่สำเร็จ'
  } finally {
    saving.value = false
  }
}

const toggleStatus = async (user: SystemUser) => {
  saving.value = true
  error.value = ''
  try {
    await userService.updateStatus(user.id, !user.isActive)
    await load()
  } catch {
    error.value = 'เปลี่ยนสถานะผู้ใช้งานไม่สำเร็จ'
  } finally {
    saving.value = false
  }
}

const remove = async (user: SystemUser) => {
  if (!(await confirm(`ต้องการลบผู้ใช้ ${user.userName ?? user.email ?? user.id} หรือไม่?`))) return
  saving.value = true
  error.value = ''
  try {
    await userService.remove(user.id)
    await load()
  } catch {
    error.value = 'ลบผู้ใช้งานไม่สำเร็จ'
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <section class="grid w-full min-w-0 max-w-none gap-6 text-slate-900">
    <header class="flex flex-wrap items-center justify-between gap-4">
      <div><p class="mb-1 text-base font-semibold text-blue-700">ผู้ดูแลระบบ</p><h1 class="m-0 text-2xl font-bold tracking-tight text-slate-900">จัดการผู้ใช้งานและสิทธิ์</h1><p class="mt-1.5 text-base text-slate-500">สร้างบัญชี กำหนดสิทธิ์ และควบคุมสถานะผู้ใช้งาน</p></div>
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="openCreate">เพิ่มผู้ใช้งาน</button>
    </header>

    <Teleport to="body">
      <div
        v-if="createOpen"
        class="fixed inset-0 z-[80] flex items-center justify-center bg-slate-950/45 p-4 backdrop-blur-sm"
        @mousedown.self="closeCreate"
      >
        <form
          class="w-full max-w-2xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-2xl"
          @submit.prevent="createUser"
        >
          <header class="border-b border-slate-100 px-6 py-5">
            <h2 class="m-0 text-xl font-bold text-slate-900">เพิ่มผู้ใช้งาน</h2>
            <p class="mt-1 text-base text-slate-500">สร้างบัญชีและกำหนดสิทธิ์เริ่มต้น</p>
          </header>

          <div class="grid gap-4 px-6 py-5 md:grid-cols-2">
            <label class="grid gap-1.5 text-base font-semibold text-slate-700">
              ชื่อผู้ใช้ <span class="text-red-600">*</span>
              <input v-model.trim="form.userName" required placeholder="ชื่อผู้ใช้" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700">
              อีเมล <span class="text-red-600">*</span>
              <input v-model.trim="form.email" required type="email" placeholder="name@example.com" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700">
              รหัสผ่าน <span class="text-red-600">*</span>
              <input v-model="form.password" required type="password" minlength="6" placeholder="อย่างน้อย 6 ตัวอักษร" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700">
              สิทธิ์เริ่มต้น
              <select v-model="form.role">
                <option v-for="role in roles" :key="role" :value="role">{{ role }}</option>
              </select>
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
              ชื่อ-นามสกุล
              <input v-model.trim="form.fullName" placeholder="ชื่อ-นามสกุล" />
            </label>
            <label class="grid gap-1.5 text-base font-semibold text-slate-700 md:col-span-2">
              โทรศัพท์
              <input v-model.trim="form.phoneNumber" placeholder="หมายเลขโทรศัพท์" />
            </label>
          </div>

          <footer class="flex justify-end gap-2 border-t border-slate-100 bg-slate-50 px-6 py-4">
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="closeCreate">ยกเลิก</button>
            <button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50 min-w-28" :disabled="saving">
              {{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}
            </button>
          </footer>
        </form>
      </div>
    </Teleport>

    <p v-if="error" class="rounded-lg border border-red-200 bg-red-50 px-3.5 py-3 text-red-700">{{ error }}</p>

    <div class="flex flex-wrap gap-3 rounded-xl border border-blue-200 bg-blue-50/70 p-4 shadow-sm">
      <input v-model="search" class="min-w-0 flex-1 rounded-lg border border-slate-300 bg-white px-3 py-2.5 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" type="search" placeholder="ค้นหาชื่อผู้ใช้ อีเมล หรือชื่อ" @keyup.enter="load" />
      <button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="load">ค้นหา</button>
    </div>

    <div class="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
      <table class="w-full min-w-[900px] border-collapse text-left">
        <thead><tr><th>ผู้ใช้งาน</th><th>อีเมล</th><th>สถานะ</th><th>สิทธิ์</th><th>จัดการ</th></tr></thead>
        <tbody>
          <tr v-for="user in users" :key="user.id" class="border-t border-slate-100 hover:bg-blue-50/40">
            <td class="px-4 py-3"><strong>{{ user.userName }}</strong><small class="mt-1 block text-slate-500">{{ user.fullName || '-' }}</small></td>
            <td class="px-4 py-3">{{ user.email }}</td>
            <td class="px-4 py-3"><span class="inline-flex rounded-full px-2.5 py-1 text-base font-semibold" :class="user.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'">{{ user.isActive ? 'ใช้งาน' : 'ระงับ' }}</span></td>
            <td class="px-4 py-3"><select v-model="selectedRoles[user.id]" class="rounded-lg border border-slate-300 bg-white px-3 py-2" :disabled="saving"><option v-for="role in roles" :key="role" :value="role">{{ role }}</option></select></td>
            <td class="px-4 py-3"><div class="flex flex-wrap justify-end gap-2"><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="saveRole(user)">บันทึกสิทธิ์</button><button class="rounded-lg px-3 py-2 font-semibold text-white disabled:opacity-50" :class="user.isActive ? 'bg-amber-500 hover:bg-amber-600' : 'bg-green-600 hover:bg-green-700'" type="button" :disabled="saving" @click="toggleStatus(user)">{{ user.isActive ? 'ระงับ' : 'เปิดใช้งาน' }}</button><button class="rounded-lg bg-red-600 px-3 py-2 font-semibold text-white hover:bg-red-700 disabled:opacity-50" type="button" :disabled="saving" @click="remove(user)">ลบ</button></div></td>
          </tr>
          <tr v-if="loading"><td colspan="5" class="px-4 py-8 text-center text-slate-500">กำลังโหลดข้อมูล...</td></tr>
          <tr v-else-if="!users.length"><td colspan="5" class="px-4 py-8 text-center text-slate-500">ไม่พบข้อมูลผู้ใช้งาน</td></tr>
        </tbody>
      </table>
    </div>
  </section>
</template>
