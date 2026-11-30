import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { BrowseCourseDetail } from './browse-course-detail';

@Component({
  selector: 'app-browse-short-course-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BrowseCourseDetail],
  template: `<app-browse-course-detail [id]="id()" [shortCourse]="true" />`,
})
export class BrowseShortCourseDetail {
  readonly id = input.required<string>();
}
