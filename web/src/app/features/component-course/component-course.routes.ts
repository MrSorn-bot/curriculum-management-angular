import { Routes } from '@angular/router';

export const COMPONENT_COURSE_ROUTES: Routes = [
  {
    path: 'component-courses',
    title: 'รายวิชาในโครงสร้าง',
    loadComponent: () => import('./component-course-list').then((m) => m.ComponentCourseList),
  },
  {
    path: 'component-courses/create',
    title: 'เพิ่มรายวิชาในกลุ่ม',
    loadComponent: () => import('./component-course-form').then((m) => m.ComponentCourseForm),
  },
  {
    path: 'component-groups/:componentGroupId/courses',
    title: 'รายวิชาในกลุ่ม',
    loadComponent: () => import('./component-course-list').then((m) => m.ComponentCourseList),
  },
  {
    path: 'component-groups/:componentGroupId/courses/create',
    title: 'เพิ่มรายวิชาในกลุ่ม',
    loadComponent: () => import('./component-course-form').then((m) => m.ComponentCourseForm),
  },
];
