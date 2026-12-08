import { CourseCurriculumUsage } from '../../core/models';

import { groupUsagesByCurriculum } from './course-usage';

const usage = (
  curriculumId: number,
  majorNameTh: string,
  overrides: Partial<CourseCurriculumUsage> = {},
): CourseCurriculumUsage => ({
  courseId: 34,
  courseCode: '41223037',
  courseNameTh: 'การออกแบบและพัฒนาฐานข้อมูล',
  courseYear: 2569,
  majorId: 1,
  majorNameTh,
  curriculumId,
  curriculumCode: `BSC-${curriculumId}`,
  curriculumNameTh: `หลักสูตร ${curriculumId}`,
  curriculumYear: 2569,
  ...overrides,
});

describe('groupUsagesByCurriculum', () => {
  it('returns no groups for no usages', () => {
    expect(groupUsagesByCurriculum([])).toEqual([]);
  });

  it('groups majors under their curriculum in first-seen order', () => {
    const groups = groupUsagesByCurriculum([
      usage(3, 'วิชาเอกวิทยาการคอมพิวเตอร์'),
      usage(7, 'วิชาเอกเทคโนโลยีการอาหาร', { curriculumYear: 2564 }),
      usage(3, 'วิชาเอกการจัดการข้อมูลและปัญญาประดิษฐ์ประยุกต์'),
    ]);

    expect(groups).toEqual([
      {
        curriculumId: 3,
        curriculumCode: 'BSC-3',
        curriculumNameTh: 'หลักสูตร 3',
        curriculumYear: 2569,
        majorNames: ['วิชาเอกวิทยาการคอมพิวเตอร์', 'วิชาเอกการจัดการข้อมูลและปัญญาประดิษฐ์ประยุกต์'],
      },
      {
        curriculumId: 7,
        curriculumCode: 'BSC-7',
        curriculumNameTh: 'หลักสูตร 7',
        curriculumYear: 2564,
        majorNames: ['วิชาเอกเทคโนโลยีการอาหาร'],
      },
    ]);
  });

  it('lists a major once even when the course sits in several of its groups', () => {
    const groups = groupUsagesByCurriculum([
      usage(3, 'วิชาเอกวิทยาการคอมพิวเตอร์'),
      usage(3, 'วิชาเอกวิทยาการคอมพิวเตอร์'),
    ]);

    expect(groups).toHaveLength(1);
    expect(groups[0].majorNames).toEqual(['วิชาเอกวิทยาการคอมพิวเตอร์']);
  });
});
