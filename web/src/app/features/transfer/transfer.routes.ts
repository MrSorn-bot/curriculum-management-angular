import { Routes } from '@angular/router';

export const TRANSFER_ROUTES: Routes = [
  {
    path: 'curriculum-transfers',
    title: 'เอกสารเทียบหลักสูตร',
    loadComponent: () => import('./curriculum-transfer-list').then((m) => m.CurriculumTransferList),
  },
  {
    path: 'curriculum-transfers/:transferId',
    title: 'รายละเอียดการเทียบหลักสูตร',
    loadComponent: () =>
      import('./curriculum-transfer-detail').then((m) => m.CurriculumTransferDetail),
  },
  {
    path: 'short-course-transfers',
    title: 'คลังหน่วยกิตระยะสั้น',
    loadComponent: () =>
      import('./short-course-transfer-list').then((m) => m.ShortCourseTransferList),
  },
  {
    path: 'short-course-transfers/source/:sourceCourseId',
    title: 'รายละเอียดการเทียบโอน',
    loadComponent: () =>
      import('./short-course-transfer-detail').then((m) => m.ShortCourseTransferDetail),
  },
];
