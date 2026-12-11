import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { BrowseCourses } from './browse-courses';

/** Same browser as courses, limited to short courses (courseType 1). */
@Component({
  selector: 'app-browse-short-courses',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BrowseCourses],
  template: `
    <app-browse-courses
      [courseType]="1"
      heading="หลักสูตรระยะสั้น"
      description="ค้นหา ดูรายละเอียดหลักสูตร และรายวิชาที่สามารถเทียบหน่วยกิตได้"
      detailBase="/browse/short-courses"
      [search]="search()"
      [majorMasterId]="majorMasterId()"
      [courseCategoryId]="courseCategoryId()"
      [year]="year()"
      [status]="status()"
    />
  `,
})
export class BrowseShortCourses {
  readonly search = input<string>();
  readonly majorMasterId = input<string>();
  readonly courseCategoryId = input<string>();
  readonly year = input<string>();
  readonly status = input<string>();
}
