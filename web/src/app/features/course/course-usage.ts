import { CourseCurriculumUsage } from '../../core/models';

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
