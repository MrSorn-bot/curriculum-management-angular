<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { lecturerService } from '@/services/lecturerService'
import { majorService } from '@/services/majorService'
import { useAppAlert } from '@/composables/useAppAlert'
import type { Lecturer, LecturerDetail, SaveLecturerAggregateRequest, SaveLecturerMajorRole, SaveLecturerQualification } from '@/models/lecturer'
import type { Major } from '@/models/major'
import LecturerAvatar from '@/components/LecturerAvatar.vue'

const lecturers = ref<Lecturer[]>([])
const majors = ref<Major[]>([])
const loading = ref(false)
const saving = ref(false)
const dialogOpen = ref(false)
const detailOpen = ref(false)
const deleting = ref<Lecturer | null>(null)
const selected = ref<LecturerDetail | null>(null)
const editingId = ref<number | null>(null)
const search = ref('')
const statusFilter = ref('ALL')
const alert = useAppAlert()
const router = useRouter()
const today = () => new Date().toISOString().slice(0, 10)
const emptyQualification = (): SaveLecturerQualification => ({ degreeLevel: '', degreeNameTh: '', graduationYear: new Date().getFullYear() })
const emptyRole = (): SaveLecturerMajorRole => ({ majorId: 0, roleType: '', startDate: today() })
const form = reactive<SaveLecturerAggregateRequest>({ lecturerNameTh: '', status: 'ACTIVE', qualifications: [], majorRoles: [] })

const filtered = computed(() => {
  const q = search.value.trim().toLocaleLowerCase('th-TH')
  return lecturers.value.filter(x => (statusFilter.value === 'ALL' || x.status === statusFilter.value) &&
    (!q || [x.lecturerNameTh, x.lecturerNameEn ?? '', x.email ?? ''].some(v => v.toLocaleLowerCase('th-TH').includes(q))))
})
const nameOf = (item: Lecturer) => [item.prefixTh, item.lecturerNameTh].filter(Boolean).join(' ')
const majorName = (id: number) => majors.value.find(x => x.majorId === id)?.majorNameTh ?? '-'

async function load() {
  loading.value = true
  try {
    const [lecturerResponse, majorResponse] = await Promise.all([
      lecturerService.getAll({ pageIndex: 1, pageSize: 500 }),
      majorService.getAll({ pageIndex: 1, pageSize: 1000 }),
    ])
    lecturers.value = lecturerResponse.data.data
    majors.value = majorResponse.data.data
  } catch { alert.error('ไม่สามารถโหลดข้อมูลอาจารย์ได้') } finally { loading.value = false }
}
function reset() {
  editingId.value = null
  Object.assign(form, { prefixTh: null, lecturerNameTh: '', lecturerNameEn: null, position: null, academicRank: null, email: null, phone: null, status: 'ACTIVE', qualifications: [], majorRoles: [] })
}
function create() { reset(); dialogOpen.value = true }
async function edit(item: Lecturer) {
  saving.value = true
  try {
    const detail = (await lecturerService.getById(item.lecturerId)).data
    editingId.value = item.lecturerId
    Object.assign(form, {
      prefixTh: detail.prefixTh, lecturerNameTh: detail.lecturerNameTh, lecturerNameEn: detail.lecturerNameEn,
      position: detail.position, academicRank: detail.academicRank, email: detail.email, phone: detail.phone, status: detail.status,
      qualifications: detail.qualifications.map(({ degreeLevel, degreeNameTh, degreeNameEn, majorFieldTh, majorFieldEn, universityNameTh, universityNameEn, graduationYear, remark }) => ({ degreeLevel, degreeNameTh, degreeNameEn, majorFieldTh, majorFieldEn, universityNameTh, universityNameEn, graduationYear, remark })),
      majorRoles: detail.majorRoles.map(({ majorId, roleType, startDate, remark }) => ({ majorId, roleType, startDate, remark })),
    })
    dialogOpen.value = true
  } catch { alert.error('ไม่สามารถโหลดรายละเอียดอาจารย์ได้') } finally { saving.value = false }
}
function showDetail(item: Lecturer) { void router.push(`/lecturers/${item.lecturerId}`) }
function close() { if (!saving.value) { dialogOpen.value = false; reset() } }
function normalizePayload(): SaveLecturerAggregateRequest {
  return {
    ...form,
    prefixTh: form.prefixTh?.trim() || null, lecturerNameTh: form.lecturerNameTh.trim(), lecturerNameEn: form.lecturerNameEn?.trim() || null,
    position: form.position?.trim() || null, academicRank: form.academicRank?.trim() || null, email: form.email?.trim() || null, phone: form.phone?.trim() || null,
    qualifications: form.qualifications.map(x => ({ ...x, degreeLevel: x.degreeLevel.trim(), degreeNameTh: x.degreeNameTh.trim() })),
    majorRoles: form.majorRoles.map(x => ({ ...x, roleType: x.roleType.trim() })),
  }
}
async function save() {
  if (!form.lecturerNameTh.trim()) return alert.error('กรุณากรอกชื่ออาจารย์ภาษาไทย')
  if (form.majorRoles.some(x => !x.majorId || !x.roleType.trim() || !x.startDate)) return alert.error('กรุณากรอกข้อมูลวิชาเอกและบทบาทให้ครบ')
  if (form.qualifications.some(x => !x.degreeLevel.trim() || !x.degreeNameTh.trim() || !x.graduationYear)) return alert.error('กรุณากรอกข้อมูลคุณวุฒิให้ครบ')
  saving.value = true
  try {
    const payload = normalizePayload()
    if (editingId.value) await lecturerService.update(editingId.value, payload)
    else await lecturerService.create(payload)
    alert.success(editingId.value ? 'แก้ไขข้อมูลอาจารย์สำเร็จ' : 'เพิ่มอาจารย์สำเร็จ')
    close(); await load()
  } catch { alert.error('บันทึกไม่สำเร็จ กรุณาตรวจสอบข้อมูลที่ซ้ำหรือความถูกต้อง') } finally { saving.value = false }
}
async function remove() {
  if (!deleting.value) return
  saving.value = true
  try { await lecturerService.remove(deleting.value.lecturerId); alert.success('ลบอาจารย์สำเร็จ'); deleting.value = null; await load() }
  catch { alert.error('ไม่สามารถลบอาจารย์ที่มีข้อมูลความสัมพันธ์อยู่ได้') } finally { saving.value = false }
}
onMounted(() => void load())
</script>

<template>
  <section class="min-w-0 text-base text-slate-900" @keydown.enter.prevent>
    <header class="mb-6 flex flex-wrap items-end justify-between gap-4"><div><p class="mb-1 text-base font-semibold text-blue-700">ข้อมูลบุคลากร</p><h1 class="m-0 text-2xl font-bold">อาจารย์</h1><p class="mt-1.5 text-base text-slate-500">ดูอาจารย์ทั้งหมดและเปิดรายละเอียดเพื่อจัดการข้อมูลหรือคุณวุฒิ การเพิ่มเข้าวิชาเอกทำจากหน้า Major</p></div></header>
    <div class="mb-4 flex flex-wrap items-end gap-4 rounded-2xl border border-blue-200 bg-blue-50/70 p-5 shadow-sm"><label class="grid min-w-0 flex-1 gap-1.5 text-base font-semibold text-slate-700">ค้นหา<input v-model="search" type="search" placeholder="ชื่ออาจารย์หรืออีเมล" /></label><label class="grid w-full gap-1.5 text-base font-semibold text-slate-700 md:w-52">สถานะ<select v-model="statusFilter"><option value="ALL">ทุกสถานะ</option><option value="ACTIVE">ใช้งาน</option><option value="INACTIVE">ไม่ใช้งาน</option></select></label></div>
    <div class="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm"><div v-if="loading" class="px-6 py-12 text-center text-slate-500">กำลังโหลดข้อมูล...</div><div v-else-if="!filtered.length" class="px-6 py-12 text-center text-slate-500">ยังไม่มีข้อมูลอาจารย์</div><div v-else class="overflow-x-auto"><table class="w-full"><thead><tr><th>อาจารย์</th><th>วิชาเอก / สาขา</th><th>ตำแหน่งวิชาการ</th><th>บทบาท</th><th>สถานะ</th><th class="text-right">จัดการ</th></tr></thead><tbody><tr v-for="item in filtered" :key="item.lecturerId"><td class="font-semibold"><div class="flex items-center gap-3"><LecturerAvatar :image-path="item.imagePath" :name="item.lecturerNameTh" /><div>{{ nameOf(item) }}<div v-if="item.lecturerNameEn" class="text-base font-normal text-slate-500">{{ item.lecturerNameEn }}</div></div></div></td><td><span class="rounded-full bg-slate-100 px-2 py-1 text-base font-semibold text-slate-700">{{ item.majorCount || 0 }} วิชาเอก</span></td><td>{{ item.academicRank || item.position || '-' }}</td><td><span class="rounded-full bg-blue-50 px-2 py-1 text-base font-semibold text-blue-700">{{ item.roleCount || 0 }} บทบาท</span></td><td><span :class="item.status === 'ACTIVE' ? 'status' : 'inactive'">{{ item.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}</span></td><td><div class="flex flex-wrap items-center justify-end gap-3"><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" @click="showDetail(item)">ดูรายละเอียด</button><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" @click="deleting = item">ลบ</button></div></td></tr></tbody></table></div></div>

    <Teleport to="body"><div v-if="dialogOpen" class="overlay" @mousedown.self="close"><form class="dialog max-w-5xl" @submit.prevent="save"><header><div><h2>{{ editingId ? 'แก้ไขอาจารย์' : 'เพิ่มอาจารย์' }}</h2><p>บันทึกข้อมูลทั้งหมดเป็นรายการเดียว</p></div><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="close">ปิด</button></header><div class="dialog-body space-y-8">
      <fieldset><legend>ข้อมูลทั่วไป</legend><div class="grid gap-4 md:grid-cols-2"><label>คำนำหน้า<input v-model="form.prefixTh" /></label><label>สถานะ<select v-model="form.status"><option value="ACTIVE">ใช้งาน</option><option value="INACTIVE">ไม่ใช้งาน</option></select></label><label>ชื่อภาษาไทย *<input v-model="form.lecturerNameTh" required /></label><label>ชื่อภาษาอังกฤษ<input v-model="form.lecturerNameEn" /></label><label>ตำแหน่ง<input v-model="form.position" /></label><label>ตำแหน่งทางวิชาการ<input v-model="form.academicRank" /></label><label>อีเมล<input v-model="form.email" type="email" /></label><label>โทรศัพท์<input v-model="form.phone" /></label></div></fieldset>
      <fieldset><div class="section-title"><legend>คุณวุฒิ</legend><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="form.qualifications.push(emptyQualification())">+ เพิ่มคุณวุฒิ</button></div><div v-for="(q, i) in form.qualifications" :key="i" class="child-card"><button class="remove" type="button" @click="form.qualifications.splice(i, 1)">ลบ</button><div class="grid gap-3 md:grid-cols-3"><label>ระดับวุฒิ *<input v-model="q.degreeLevel" placeholder="เช่น ปริญญาโท" /></label><label>ชื่อปริญญา (ไทย) *<input v-model="q.degreeNameTh" /></label><label>ปีที่จบ *<input v-model.number="q.graduationYear" type="number" /></label><label>สาขา (ไทย)<input v-model="q.majorFieldTh" /></label><label>สถาบัน (ไทย)<input v-model="q.universityNameTh" /></label><label>หมายเหตุ<input v-model="q.remark" /></label></div></div></fieldset>
      <fieldset><div class="section-title"><legend>วิชาเอกและบทบาท</legend><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" @click="form.majorRoles.push(emptyRole())">+ เพิ่มวิชาเอก/บทบาท</button></div><div v-for="(r, i) in form.majorRoles" :key="i" class="child-card"><button class="remove" type="button" @click="form.majorRoles.splice(i, 1)">ลบ</button><div class="grid gap-3 md:grid-cols-2"><label>วิชาเอก *<select v-model.number="r.majorId"><option :value="0">เลือกวิชาเอก</option><option v-for="major in majors" :key="major.majorId" :value="major.majorId">{{ major.majorNameTh }}</option></select></label><label>บทบาท *<input v-model="r.roleType" placeholder="ระบุบทบาทตามข้อมูลจริง" /></label><label>วันที่เริ่ม *<input v-model="r.startDate" type="date" /></label><label class="md:col-span-2">หมายเหตุ<input v-model="r.remark" /></label></div></div></fieldset>
    </div><footer><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" type="button" :disabled="saving" @click="close">ยกเลิก</button><button class="inline-flex min-h-11 items-center justify-center rounded-xl bg-blue-600 px-4 text-base font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50" :disabled="saving">{{ saving ? 'กำลังบันทึก...' : 'บันทึก' }}</button></footer></form></div>
    <div v-if="detailOpen && selected" class="overlay" @mousedown.self="detailOpen = false"><section class="dialog max-w-3xl"><header><div><h2>{{ nameOf(selected) }}</h2><p>{{ selected.email || 'ไม่มีอีเมล' }}</p></div><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" @click="detailOpen = false">ปิด</button></header><div class="dialog-body space-y-6"><section><h3>ข้อมูลทั่วไป</h3><p>{{ selected.academicRank || selected.position || '-' }} · {{ selected.phone || '-' }} · {{ selected.status === 'ACTIVE' ? 'ใช้งาน' : 'ไม่ใช้งาน' }}</p></section><section><h3>คุณวุฒิ</h3><p v-if="!selected.qualifications.length" class="text-slate-500">ไม่มีข้อมูล</p><ul v-else><li v-for="q in selected.qualifications" :key="q.qualificationId">{{ q.degreeLevel }} — {{ q.degreeNameTh }} {{ q.majorFieldTh ? `(${q.majorFieldTh})` : '' }}, {{ q.universityNameTh || '-' }} ({{ q.graduationYear }})</li></ul></section><section><h3>วิชาเอกและบทบาท</h3><p v-if="!selected.majorRoles.length" class="text-slate-500">ไม่มีข้อมูล</p><ul v-else><li v-for="r in selected.majorRoles" :key="r.lecturerMajorRoleId"><strong>{{ r.majorNameTh }}</strong> — {{ r.roleType }} · วันที่เริ่ม: {{ r.startDate }}</li></ul></section></div></section></div>
    <div v-if="deleting" class="overlay"><section class="dialog max-w-md"><header><h2>ลบอาจารย์</h2></header><div class="dialog-body">ต้องการลบ <strong>{{ nameOf(deleting) }}</strong> หรือไม่? ระบบจะปฏิเสธการลบหากมีข้อมูลความสัมพันธ์อยู่</div><footer><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-slate-300 bg-white px-4 text-base font-medium text-slate-700 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50" :disabled="saving" @click="deleting = null">ยกเลิก</button><button class="inline-flex min-h-11 items-center justify-center rounded-xl border border-red-200 bg-red-50 px-4 text-base font-medium text-red-700 transition hover:bg-red-100 disabled:cursor-not-allowed disabled:opacity-50" :disabled="saving" @click="remove">{{ saving ? 'กำลังลบ...' : 'ลบ' }}</button></footer></section></div></Teleport>
  </section>
</template>

<style scoped>
input, select { width:100%; min-height:2.5rem; border:1px solid #cbd5e1; border-radius:.5rem; padding:.625rem .75rem; background:white; } input:focus,select:focus{border-color:#60a5fa;outline:0;box-shadow:0 0 0 3px #dbeafe} label{display:grid;gap:.35rem;font-size: 1rem;font-weight:600;color:#334155}.overlay{position:fixed;inset:0;z-index:80;display:flex;align-items:center;justify-content:center;padding:1rem;background:#0f172a73;backdrop-filter:blur(3px)}.dialog{max-height:calc(100dvh - 2rem);width:100%;overflow:auto;border:1px solid #e2e8f0;border-radius:1rem;background:#fff;box-shadow:0 25px 50px #0f172a40}.dialog header,.dialog footer{display:flex;align-items:start;justify-content:space-between;gap:1rem;padding:1.25rem 1.5rem;border-bottom:1px solid #e2e8f0}.dialog header h2,.dialog header p{margin:0}.dialog header p{margin-top:.25rem;color:#64748b;font-size: 1rem}.dialog-body{padding:1.5rem}.dialog footer{justify-content:flex-end;border-top:1px solid #e2e8f0;border-bottom:0;background:#f8fafc}fieldset{border:0;margin:0;padding:0}legend,h3{font-size:1rem;font-weight:700;margin-bottom:.8rem}.section-title{display:flex;justify-content:space-between;align-items:center}.child-card{position:relative;margin-top:.75rem;padding:1rem;border:1px solid #e2e8f0;border-radius:.75rem;background:#f8fafc}.remove{position:absolute;right:.75rem;top:.5rem;color:#b91c1c;font-size: 1rem;font-weight:700}.child-card .grid{padding-top:1rem}ul{margin:.5rem 0;padding-left:1.25rem;color:#475569}li+li{margin-top:.5rem}
</style>
