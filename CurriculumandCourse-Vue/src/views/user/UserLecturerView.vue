<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import LecturerAvatar from '@/components/LecturerAvatar.vue'
import UserBreadcrumb from '@/components/UserBreadcrumb.vue'
import type { Curriculum } from '@/models/curriculum'
import type { LecturerMajorRole } from '@/models/lecturer-major-role'
import { curriculumService } from '@/services/curriculumService'
import { lecturerService } from '@/services/lecturerService'
import { fetchAllPages } from '@/utils/fetchAllPages'
import './browse.css'

interface MajorLecturer {
  lecturerId: number
  name: string
  lecturerNameEn: string | null
  academicRank: string | null
  imagePath: string | null
  roles: string[]
  sortOrder: number
}

interface MajorGroup {
  majorId: number
  majorNameTh: string
  majorNameEn: string | null
  lecturers: MajorLecturer[]
}

interface CurriculumGroup {
  curriculumId: number
  curriculumCode: string
  curriculumNameTh: string
  majors: MajorGroup[]
}

const route = useRoute()
const router = useRouter()

const curriculums = ref<Curriculum[]>([])
const roles = ref<LecturerMajorRole[]>([])
const curriculumId = ref<number | null>(Number(route.query.curriculumId) || null)
const search = ref('')
const loading = ref(false)
const errorMessage = ref('')

const lecturerName = (role: LecturerMajorRole) =>
  [role.prefixTh, role.lecturerNameTh].filter(Boolean).join(' ')

const loadCurriculums = async () => {
  try {
    curriculums.value = await fetchAllPages((pageIndex) =>
      curriculumService.getAll({ pageIndex, pageSize: 100 }),
    )
  } catch {
    curriculums.value = []
  }
}

const loadRoles = async () => {
  loading.value = true
  errorMessage.value = ''
  try {
    roles.value = await fetchAllPages((pageIndex) =>
      lecturerService.getRoles({ curriculumId: curriculumId.value, pageIndex, pageSize: 200 }),
    )
  } catch {
    roles.value = []
    errorMessage.value = 'ไม่สามารถโหลดข้อมูลอาจารย์ได้ กรุณาลองใหม่อีกครั้ง'
  } finally {
    loading.value = false
  }
}

const groups = computed<CurriculumGroup[]>(() => {
  const keyword = search.value.trim().toLocaleLowerCase('th-TH')
  const curriculumMap = new Map<number, CurriculumGroup>()

  for (const role of roles.value) {
    if (role.lecturerStatus && role.lecturerStatus !== 'ACTIVE') continue

    const searchable = [
      lecturerName(role),
      role.lecturerNameEn ?? '',
      role.academicRank ?? '',
      role.roleType,
      role.majorNameTh,
      role.curriculumNameTh,
    ]
      .join(' ')
      .toLocaleLowerCase('th-TH')
    if (keyword && !searchable.includes(keyword)) continue

    let curriculum = curriculumMap.get(role.curriculumId)
    if (!curriculum) {
      curriculum = {
        curriculumId: role.curriculumId,
        curriculumCode: role.curriculumCode,
        curriculumNameTh: role.curriculumNameTh,
        majors: [],
      }
      curriculumMap.set(role.curriculumId, curriculum)
    }

    let major = curriculum.majors.find((item) => item.majorId === role.majorId)
    if (!major) {
      major = { majorId: role.majorId, majorNameTh: role.majorNameTh, majorNameEn: role.majorNameEn, lecturers: [] }
      curriculum.majors.push(major)
    }

    // A lecturer can hold several roles in one major; show them once with every role listed.
    const lecturer = major.lecturers.find((item) => item.lecturerId === role.lecturerId)
    if (lecturer) {
      if (!lecturer.roles.includes(role.roleType)) lecturer.roles.push(role.roleType)
      lecturer.sortOrder = Math.min(lecturer.sortOrder, role.sortOrder)
    } else {
      major.lecturers.push({
        lecturerId: role.lecturerId,
        name: lecturerName(role),
        lecturerNameEn: role.lecturerNameEn,
        academicRank: role.academicRank,
        imagePath: role.lecturerImagePath ?? null,
        roles: [role.roleType],
        sortOrder: role.sortOrder,
      })
    }
  }

  const result = [...curriculumMap.values()]
  for (const curriculum of result) {
    curriculum.majors.sort((a, b) => a.majorNameTh.localeCompare(b.majorNameTh, 'th'))
    for (const major of curriculum.majors) major.lecturers.sort((a, b) => a.sortOrder - b.sortOrder)
  }
  return result.sort((a, b) => a.curriculumCode.localeCompare(b.curriculumCode, 'th'))
})

const lecturerCount = computed(() =>
  new Set(groups.value.flatMap((c) => c.majors.flatMap((m) => m.lecturers.map((l) => l.lecturerId)))).size,
)

watch(curriculumId, (value) => {
  void router.replace({ query: value ? { curriculumId: String(value) } : {} })
  void loadRoles()
})

onMounted(() => {
  void loadCurriculums()
  void loadRoles()
})
</script>

<template>
  <section class="browse-page grid gap-6 text-slate-900">
    <UserBreadcrumb :items="[{ label: 'หน้าหลัก', to: '/browse' }, { label: 'อาจารย์' }]" />
    <header class="browse-header">
      <div>
        <p class="browse-eyebrow">ข้อมูลบุคลากร</p>
        <h1 class="browse-page-title">อาจารย์ประจำวิชาเอก</h1>
        <p class="browse-page-description">ดูว่าวิชาเอกในแต่ละหลักสูตรมีอาจารย์ท่านใดบ้าง พร้อมบทบาทในวิชาเอก</p>
      </div>
    </header>

    <div class="browse-toolbar" role="search" aria-label="ค้นหาและกรองอาจารย์">
      <input
        v-model="search"
        class="wide"
        type="search"
        placeholder="ค้นหาชื่ออาจารย์ วิชาเอก หรือบทบาท"
        aria-label="ค้นหาชื่ออาจารย์ วิชาเอก หรือบทบาท"
      />
      <select v-model="curriculumId" aria-label="หลักสูตร">
        <option :value="null">ทุกหลักสูตร</option>
        <option v-for="item in curriculums" :key="item.curriculumId" :value="item.curriculumId">
          {{ item.curriculumCode }} {{ item.curriculumNameTh }}
        </option>
      </select>
    </div>

    <div v-if="errorMessage" class="browse-error">{{ errorMessage }}</div>
    <div v-if="loading" class="browse-table-card browse-state state-loading">กำลังโหลดข้อมูล...</div>
    <div v-else-if="groups.length === 0" class="browse-table-card browse-state">ไม่พบข้อมูลอาจารย์</div>

    <template v-else>
      <p class="text-slate-500">พบอาจารย์ {{ lecturerCount }} ท่าน ใน {{ groups.length }} หลักสูตร</p>

      <section v-for="curriculum in groups" :key="curriculum.curriculumId" class="grid gap-4">
        <div class="browse-section-heading">
          <h2>
            <span class="result-code mr-2">{{ curriculum.curriculumCode }}</span>
            {{ curriculum.curriculumNameTh }}
          </h2>
        </div>

        <div class="grid gap-4 lg:grid-cols-2">
          <article
            v-for="major in curriculum.majors"
            :key="major.majorId"
            class="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm"
          >
            <header class="mb-4 flex flex-wrap items-baseline justify-between gap-2 border-b border-slate-100 pb-3">
              <div class="min-w-0">
                <h3 class="m-0 text-lg font-bold text-slate-900">{{ major.majorNameTh }}</h3>
                <p v-if="major.majorNameEn" class="m-0 text-slate-500">{{ major.majorNameEn }}</p>
              </div>
              <span class="rounded-full bg-blue-50 px-2.5 py-1 text-sm font-semibold text-blue-700">
                {{ major.lecturers.length }} ท่าน
              </span>
            </header>

            <ul class="m-0 grid list-none gap-3 p-0">
              <li v-for="lecturer in major.lecturers" :key="lecturer.lecturerId" class="flex items-center gap-3">
                <LecturerAvatar :image-path="lecturer.imagePath" :name="lecturer.name" :size="48" />
                <div class="min-w-0 flex-1">
                  <p class="m-0 font-semibold text-slate-900">{{ lecturer.name }}</p>
                  <p class="m-0 text-slate-500">
                    {{ [lecturer.academicRank, lecturer.lecturerNameEn].filter(Boolean).join(' · ') || '-' }}
                  </p>
                  <div class="mt-1 flex flex-wrap gap-1.5">
                    <span
                      v-for="role in lecturer.roles"
                      :key="role"
                      class="rounded-full bg-slate-100 px-2 py-0.5 text-sm font-medium text-slate-700"
                    >
                      {{ role }}
                    </span>
                  </div>
                </div>
              </li>
            </ul>
          </article>
        </div>
      </section>
    </template>
  </section>
</template>
