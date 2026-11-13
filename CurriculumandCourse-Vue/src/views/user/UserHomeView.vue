<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { ArrowUpRight, BookOpen, FileText, GraduationCap, Search, Timer, Users } from 'lucide-vue-next'
import './browse.css'

const router = useRouter()
const courseSearch = ref('')

const homeNotice = 'ข้อมูลที่แสดงในระบบเป็นข้อมูลที่บันทึกไว้ภายในคณะวิทยาศาสตร์และเทคโนโลยี'

const searchableInformation = [
  {
    title: 'หลักสูตร',
    description: 'รายละเอียดหลักสูตร สาขาวิชา และโครงสร้างการเรียน',
    icon: GraduationCap,
    iconClass: 'bg-blue-50 text-blue-800',
    to: '/browse/curriculums',
  },
  {
    title: 'รายวิชา',
    description: 'ค้นหารายวิชาตามสาขาและประเภทรายวิชา',
    icon: BookOpen,
    iconClass: 'bg-cyan-50 text-cyan-800',
    to: '/browse/courses',
  },
  {
    title: 'หลักสูตรระยะสั้น',
    description: 'ดูหลักสูตร รายละเอียดรายวิชา และข้อมูลเทียบหน่วยกิต',
    icon: Timer,
    iconClass: 'bg-emerald-50 text-emerald-800',
    to: '/browse/short-courses',
  },
  {
    title: 'เอกสารเทียบหลักสูตร',
    description: 'เอกสารผลการเทียบหลักสูตรเก่าและหลักสูตรใหม่',
    icon: FileText,
    iconClass: 'bg-orange-50 text-orange-800',
    to: '/browse/course-comparisons',
  },
  {
    title: 'อาจารย์',
    description: 'อาจารย์ประจำวิชาเอกในแต่ละหลักสูตร พร้อมบทบาท',
    icon: Users,
    iconClass: 'bg-violet-50 text-violet-800',
    to: '/browse/lecturers',
  },
]

const submitCourseSearch = async () => {
  const keyword = courseSearch.value.trim()
  await router.push({
    path: '/browse/courses',
    query: keyword ? { search: keyword } : {},
  })
}
</script>

<template>
  <section class="browse-page browse-home grid gap-8 text-slate-900">
    <header class="browse-home-header">
      <p class="browse-eyebrow">คณะวิทยาศาสตร์และเทคโนโลยี</p>
      <h1 class="browse-page-title">ระบบข้อมูลหลักสูตรและรายวิชา</h1>
      <p class="browse-page-description">
        ค้นหาหลักสูตร โครงสร้างสาขา รายวิชา และเอกสารเทียบหลักสูตรของคณะ
      </p>
      <form class="browse-home-search" role="search" @submit.prevent="submitCourseSearch">
        <label class="sr-only" for="home-course-search">ค้นหารายวิชา</label>
        <input
          id="home-course-search"
          v-model="courseSearch"
          type="search"
          placeholder="ค้นหาด้วยรหัสหรือชื่อรายวิชา"
        />
        <button type="submit">
          <Search :size="18" aria-hidden="true" />
          <span>ค้นหา</span>
        </button>
      </form>
    </header>

    <section aria-labelledby="browse-sections-heading">
      <div class="browse-section-heading">
        <div>
          <h2 id="browse-sections-heading">เลือกข้อมูลที่ต้องการ</h2>
          <p>เข้าถึงข้อมูลหลักของคณะได้โดยตรง</p>
        </div>
      </div>
      <div class="browse-home-links">
        <RouterLink v-for="item in searchableInformation" :key="item.to" :to="item.to" class="browse-home-link">
          <span class="browse-home-icon" :class="item.iconClass">
            <component :is="item.icon" :size="20" aria-hidden="true" />
          </span>
          <h2>{{ item.title }}</h2>
          <p>{{ item.description }}</p>
          <ArrowUpRight :size="17" class="mt-auto self-end text-slate-400" aria-hidden="true" />
        </RouterLink>
      </div>
    </section>

    <p class="m-0 border-t border-slate-200 pt-5 text-sm text-slate-500">{{ homeNotice }}</p>
  </section>
</template>
