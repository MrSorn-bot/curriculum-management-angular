import { Routes } from '@angular/router';

import { adminGuard, staffGuard } from '../core/auth/auth.guard';

/** Staff/Admin back-office pages rendered inside MainLayout. Paths match the original Vue app. */
export const MANAGEMENT_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: '',
    canActivateChild: [staffGuard],
    children: [
      {
        path: 'dashboard',
        title: 'หน้าหลัก',
        loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'curriculums',
        title: 'จัดการหลักสูตร',
        loadComponent: () => import('./curriculum/curriculum-list').then((m) => m.CurriculumList),
      },
      { path: '', loadChildren: () => import('./major/major.routes').then((m) => m.MAJOR_ROUTES) },
      {
        path: '',
        loadChildren: () =>
          import('./component-group/component-group.routes').then((m) => m.COMPONENT_GROUP_ROUTES),
      },
      {
        path: '',
        loadChildren: () =>
          import('./component-course/component-course.routes').then(
            (m) => m.COMPONENT_COURSE_ROUTES,
          ),
      },
      {
        path: '',
        loadChildren: () => import('./course/course.routes').then((m) => m.COURSE_ROUTES),
      },
      {
        path: '',
        loadChildren: () => import('./transfer/transfer.routes').then((m) => m.TRANSFER_ROUTES),
      },
      {
        path: 'major-masters',
        title: 'วิชาเอก / สาขา',
        loadComponent: () => import('./master/major-master-list').then((m) => m.MajorMasterList),
      },
      { path: 'lecturers', pathMatch: 'full', redirectTo: 'curriculums' },
      {
        path: 'lecturers/:lecturerId',
        title: 'ข้อมูลอาจารย์',
        loadComponent: () => import('./lecturer/lecturer-detail').then((m) => m.LecturerDetailPage),
      },
    ],
  },
  {
    path: '',
    canActivateChild: [adminGuard],
    children: [
      {
        path: 'component-types',
        title: 'หมวดวิชา',
        loadComponent: () =>
          import('./master/component-type-list').then((m) => m.ComponentTypeList),
      },
      {
        path: 'group-types',
        title: 'กลุ่มวิชา',
        loadComponent: () => import('./master/group-type-list').then((m) => m.GroupTypeList),
      },
      {
        path: 'component-types/:componentTypeId/group-types',
        title: 'กลุ่มวิชา',
        loadComponent: () => import('./master/group-type-list').then((m) => m.GroupTypeList),
      },
      {
        path: 'admin/users',
        title: 'ผู้ใช้งานและสิทธิ์',
        loadComponent: () => import('./admin/user-management').then((m) => m.UserManagement),
      },
    ],
  },
];
