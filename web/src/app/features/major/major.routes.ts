import { Routes } from '@angular/router';

export const MAJOR_ROUTES: Routes = [
  {
    path: 'majors',
    title: 'วิชาเอก / สาขา',
    loadComponent: () => import('./major-list').then((m) => m.MajorList),
  },
  {
    path: 'curriculums/:curriculumId/majors',
    title: 'วิชาเอก / สาขา',
    loadComponent: () => import('./major-list').then((m) => m.MajorList),
  },
  {
    path: 'majors/create',
    title: 'เพิ่มวิชาเอก',
    loadComponent: () => import('./major-form').then((m) => m.MajorForm),
  },
  {
    path: 'curriculums/:curriculumId/majors/create',
    title: 'เพิ่มวิชาเอก',
    loadComponent: () => import('./major-form').then((m) => m.MajorForm),
  },
  {
    path: 'majors/:majorId/edit',
    title: 'แก้ไขวิชาเอก',
    loadComponent: () => import('./major-form').then((m) => m.MajorForm),
  },
  {
    path: 'curriculums/:curriculumId/majors/:majorId/lecturers',
    title: 'อาจารย์ประจำวิชาเอก',
    loadComponent: () => import('./major-lecturers').then((m) => m.MajorLecturers),
  },
  {
    path: 'majors/:majorId/component-types',
    title: 'โครงสร้างหลักสูตร',
    loadComponent: () => import('./major-component-types').then((m) => m.MajorComponentTypes),
  },
];
