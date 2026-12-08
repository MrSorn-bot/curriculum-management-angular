import { Resource, computed, inject, resource } from '@angular/core';

import { CourseCurriculumUsage } from '../../core/models';
import { CourseCodeRequestApi } from '../../core/services/course.service';
import { fetchAllPages } from '../../core/utils/files';

export type LoadState = 'loading' | 'error' | 'ready';

/** A reload of data already on screen counts as ready, so the list stays put instead of flashing. */
export function loadStateOf(resource: Resource<unknown>): LoadState {
  if (resource.error()) return 'error';
  return resource.isLoading() && !resource.hasValue() ? 'loading' : 'ready';
}

/**
 * Loads what the course usage panels show: the curricula that use a course and the other units
 * that requested it. Nothing loads while `courseId` returns undefined, so each page decides when
 * (for example, not for short courses). Call it in an injection context, e.g. a field initializer.
 */
export function courseUsageData(courseId: () => number | undefined) {
  const requestApi = inject(CourseCodeRequestApi);
  const usages = resource({
    params: courseId,
    loader: ({ params }) => requestApi.getCurriculumUsages(params),
  });
  const requests = resource({
    params: courseId,
    loader: ({ params }) =>
      fetchAllPages((pageIndex) =>
        requestApi.getAll({ courseId: params, pageIndex, pageSize: 100 }),
      ),
  });
  // value() throws while a resource is in error, so the lists check hasValue() first.
  const usageList = computed(() => (usages.hasValue() ? usages.value() : []));
  const requestList = computed(() => (requests.hasValue() ? requests.value() : []));
  return {
    usageList,
    requestList,
    curriculumGroups: computed(() => groupUsagesByCurriculum(usageList())),
    usagesState: computed(() => loadStateOf(usages)),
    requestsState: computed(() => loadStateOf(requests)),
    reloadRequests: () => requests.reload(),
  };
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
