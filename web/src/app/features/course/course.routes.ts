import { Routes } from '@angular/router';

import type { CourseDetailOrigin } from './course-detail';

export const COURSE_ROUTES: Routes = [
  {
    path: 'courses',
    title: 'รายวิชา',
    loadComponent: () => import('./course-list').then((m) => m.CourseList),
  },
  {
    path: 'courses/create',
    title: 'เพิ่มรายวิชา',
    loadComponent: () => import('./course-form').then((m) => m.CourseForm),
  },
  {
    path: 'courses/:courseId',
    title: 'รายละเอียดรายวิชา',
    data: { origin: 'courses' satisfies CourseDetailOrigin },
    loadComponent: () => import('./course-detail').then((m) => m.CourseDetail),
  },
  {
    path: 'courses/:courseId/edit',
    title: 'แก้ไขรายวิชา',
    loadComponent: () => import('./course-form').then((m) => m.CourseForm),
  },
  {
    path: 'course-code-requests',
    title: 'การขอรหัสวิชา',
    loadComponent: () => import('./course-code-request-list').then((m) => m.CourseCodeRequestList),
  },
  {
    path: 'course-code-requests/:courseId',
    title: 'รายละเอียดการนำรายวิชาไปใช้',
    data: { origin: 'course-code-requests' satisfies CourseDetailOrigin },
    loadComponent: () => import('./course-detail').then((m) => m.CourseDetail),
  },
  {
    path: 'similarity-check',
    title: 'ตรวจสอบข้อมูลซ้ำ',
    loadComponent: () => import('./similarity-check').then((m) => m.SimilarityCheck),
  },
];
