import { Routes } from '@angular/router';

/** Read-only browsing site, open to visitors without an account, rendered inside UserLayout. */
export const BROWSE_ROUTES: Routes = [
  {
    path: '',
    title: 'หน้าหลัก',
    loadComponent: () => import('./browse-home').then((m) => m.BrowseHome),
  },
  {
    path: 'curriculums',
    title: 'หลักสูตร',
    loadComponent: () => import('./browse-curriculums').then((m) => m.BrowseCurriculums),
  },
  {
    path: 'curriculums/:id',
    title: 'รายละเอียดหลักสูตร',
    loadComponent: () => import('./browse-curriculum-detail').then((m) => m.BrowseCurriculumDetail),
  },
  {
    path: 'courses',
    title: 'รายวิชา',
    loadComponent: () => import('./browse-courses').then((m) => m.BrowseCourses),
  },
  {
    path: 'courses/:id',
    title: 'รายละเอียดรายวิชา',
    loadComponent: () => import('./browse-course-detail').then((m) => m.BrowseCourseDetail),
  },
  {
    path: 'short-courses',
    title: 'หลักสูตรระยะสั้น',
    loadComponent: () => import('./browse-short-courses').then((m) => m.BrowseShortCourses),
  },
  {
    path: 'short-courses/:id',
    title: 'รายละเอียดหลักสูตรระยะสั้น',
    loadComponent: () =>
      import('./browse-short-course-detail').then((m) => m.BrowseShortCourseDetail),
  },
  {
    path: 'course-comparisons',
    title: 'เอกสารเทียบหลักสูตร',
    loadComponent: () =>
      import('./browse-course-comparisons').then((m) => m.BrowseCourseComparisons),
  },
  {
    path: 'course-comparisons/:id',
    title: 'รายละเอียดการเทียบหลักสูตร',
    loadComponent: () =>
      import('./browse-course-comparison-detail').then((m) => m.BrowseCourseComparisonDetail),
  },
  {
    path: 'lecturers',
    title: 'อาจารย์',
    loadComponent: () => import('./browse-lecturers').then((m) => m.BrowseLecturers),
  },
  { path: 'credit-bank', redirectTo: 'short-courses' },
];
