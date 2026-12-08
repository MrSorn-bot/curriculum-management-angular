import { Routes } from '@angular/router';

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
    loadComponent: () =>
      import('./course-code-request-detail').then((m) => m.CourseCodeRequestDetail),
  },
  {
    path: 'similarity-check',
    title: 'ตรวจสอบข้อมูลซ้ำ',
    loadComponent: () => import('./similarity-check').then((m) => m.SimilarityCheck),
  },
];
