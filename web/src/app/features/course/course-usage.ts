import { Resource } from '@angular/core';

import { CourseCurriculumUsage } from '../../core/models';

export type LoadState = 'loading' | 'error' | 'ready';

/** A reload of data already on screen counts as ready, so the list stays put instead of flashing. */
export function loadStateOf(resource: Resource<unknown>): LoadState {
  if (resource.error()) return 'error';
  return resource.isLoading() && !resource.hasValue() ? 'loading' : 'ready';
}

export interface CurriculumUsageGroup {
  curriculumId: number;
  curriculumCode: string;
  curriculumNameTh: string;
  curriculumYear: number;
  majorNames: string[];
}

/** Groups structure usages by curriculum, listing each major once per curriculum. */
export function groupUsagesByCurriculum(usages: CourseCurriculumUsage[]): CurriculumUsageGroup[] {
  const groups = new Map<number, CurriculumUsageGroup>();
  for (const u of usages) {
    let group = groups.get(u.curriculumId);
    if (!group) {
      group = {
        curriculumId: u.curriculumId,
        curriculumCode: u.curriculumCode,
        curriculumNameTh: u.curriculumNameTh,
        curriculumYear: u.curriculumYear,
        majorNames: [],
      };
      groups.set(u.curriculumId, group);
    }
    if (!group.majorNames.includes(u.majorNameTh)) group.majorNames.push(u.majorNameTh);
  }
  return [...groups.values()];
}
