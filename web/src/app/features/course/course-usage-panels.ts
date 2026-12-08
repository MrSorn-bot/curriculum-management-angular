import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseCodeRequest } from '../../core/models';
import { formatThaiDate } from '../../core/utils/labels';
import { Icon } from '../../shared/ui/icon';
import { StatusBadge } from '../../shared/ui/status-badge';
import { CurriculumUsageGroup, LoadState } from './course-usage';

/**
 * The "curricula that use this course" and "other units that use it" cards, shared by the staff
 * course page and the browse course page. Staff actions are only raised as outputs.
 */
@Component({
  selector: 'app-course-usage-panels',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, StatusBadge],
  templateUrl: './course-usage-panels.html',
})
export class CourseUsagePanels {
  readonly curriculumGroups = input.required<CurriculumUsageGroup[]>();
  readonly usagesState = input<LoadState>('ready');
  readonly requests = input.required<CourseCodeRequest[]>();
  readonly requestsState = input<LoadState>('ready');
  /** Which site the curriculum links open in. */
  readonly site = input<'staff' | 'browse'>('staff');
  readonly canManage = input(false);

  readonly add = output<void>();
  readonly edit = output<CourseCodeRequest>();
  readonly remove = output<CourseCodeRequest>();

  protected readonly formatDate = formatThaiDate;

  protected curriculumLink(curriculumId: number): (string | number)[] {
    return this.site() === 'browse'
      ? ['/browse/curriculums', curriculumId]
      : ['/curriculums', curriculumId, 'majors'];
  }
}
