import { Routes } from '@angular/router';

export const COMPONENT_GROUP_ROUTES: Routes = [
  {
    path: 'component-groups',
    title: 'กลุ่มวิชา',
    loadComponent: () => import('./component-group-list').then((m) => m.ComponentGroupList),
  },
  {
    path: 'component-groups/create',
    title: 'เพิ่มกลุ่มวิชา',
    loadComponent: () => import('./component-group-form').then((m) => m.ComponentGroupForm),
  },
  {
    path: 'component-groups/sync',
    title: 'ซิงก์กลุ่มวิชา',
    loadComponent: () => import('./component-group-sync').then((m) => m.ComponentGroupSync),
  },
  {
    path: 'component-groups/:componentGroupId/edit',
    title: 'แก้ไขกลุ่มวิชา',
    loadComponent: () => import('./component-group-form').then((m) => m.ComponentGroupForm),
  },
  {
    path: 'majors/:majorId/component-types/:componentTypeId/groups',
    title: 'กลุ่มวิชา',
    loadComponent: () => import('./component-group-list').then((m) => m.ComponentGroupList),
  },
  {
    path: 'majors/:majorId/component-types/:componentTypeId/groups/copy',
    title: 'คัดลอกโครงสร้าง',
    loadComponent: () => import('./component-group-copy').then((m) => m.ComponentGroupCopy),
  },
  {
    path: 'majors/:majorId/component-groups',
    pathMatch: 'full',
    redirectTo: ({ params }) => `/majors/${params['majorId']}/component-types`,
  },
  {
    path: 'majors/:majorId/component-groups/create',
    title: 'เพิ่มกลุ่มวิชา',
    loadComponent: () => import('./component-group-form').then((m) => m.ComponentGroupForm),
  },
];
