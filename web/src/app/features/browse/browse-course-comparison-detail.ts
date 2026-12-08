import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { CurriculumTransferDetail } from '../transfer/curriculum-transfer-detail';

@Component({
  selector: 'app-browse-course-comparison-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurriculumTransferDetail],
  template: `<app-curriculum-transfer-detail [transferId]="id()" [browse]="true" />`,
})
export class BrowseCourseComparisonDetail {
  readonly id = input.required<string>();
}
