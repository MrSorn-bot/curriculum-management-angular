import type { Course } from '../models';
import { countCoursesByCategory, tally, toCountItems, toPieItems } from './chart-data';

function course(overrides: Partial<Course>): Course {
  return {
    courseId: 1,
    courseCategoryId: 1,
    courseCategoryNameTh: 'วิชาบังคับ',
    majorMasterId: 1,
    majorMasterCode: null,
    majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
    courseCode: null,
    courseNameTh: 'รายวิชา',
    courseNameEn: null,
    courseYear: null,
    credit: 3,
    lectureHours: 2,
    practiceHours: 2,
    selfStudyHours: 5,
    descriptionTh: null,
    descriptionEn: null,
    status: 'ACTIVE',
    courseType: 0,
    ...overrides,
  };
}

describe('toPieItems', () => {
  it('turns counts into shares that add up to 100%', () => {
    const items = toPieItems([
      { name: 'ปกติ', value: 6 },
      { name: 'ระยะสั้น', value: 3 },
      { name: 'ฝึกงาน', value: 1 },
    ]);

    expect(items).toEqual([
      { name: 'ปกติ', credits: 6, percentage: 60 },
      { name: 'ระยะสั้น', credits: 3, percentage: 30 },
      { name: 'ฝึกงาน', credits: 1, percentage: 10 },
    ]);
  });

  it('drops empty slices but keeps the others in order', () => {
    const items = toPieItems([
      { name: 'ปกติ', value: 4 },
      { name: 'ระยะสั้น', value: 0 },
      { name: 'ฝึกงาน', value: 4 },
    ]);

    expect(items.map((item) => item.name)).toEqual(['ปกติ', 'ฝึกงาน']);
    expect(items.every((item) => item.percentage === 50)).toBe(true);
  });

  it('returns no slices when every count is zero, so the chart can show "no data"', () => {
    expect(toPieItems([{ name: 'ปกติ', value: 0 }])).toEqual([]);
    expect(toPieItems([])).toEqual([]);
  });

  it('gives a single non-empty row the whole pie', () => {
    expect(toPieItems([{ name: 'ปกติ', value: 7 }])).toEqual([
      { name: 'ปกติ', credits: 7, percentage: 100 },
    ]);
  });
});

describe('countCoursesByCategory', () => {
  it('counts courses per category id', () => {
    const rows = countCoursesByCategory([
      course({ courseId: 1, courseCategoryId: 10, courseCategoryNameTh: 'วิชาบังคับ' }),
      course({ courseId: 2, courseCategoryId: 10, courseCategoryNameTh: 'วิชาบังคับ' }),
      course({ courseId: 3, courseCategoryId: 11, courseCategoryNameTh: 'วิชาเลือก' }),
    ]);

    expect(rows).toEqual([
      { label: 'วิชาบังคับ', hint: 'วิทยาการคอมพิวเตอร์', value: 2 },
      { label: 'วิชาเลือก', hint: 'วิทยาการคอมพิวเตอร์', value: 1 },
    ]);
  });

  it('keeps same-named categories of different major masters apart, with the major as hint', () => {
    const rows = countCoursesByCategory([
      course({ courseCategoryId: 10, majorMasterNameTh: 'วิทยาการคอมพิวเตอร์' }),
      course({ courseCategoryId: 20, majorMasterNameTh: 'เทคโนโลยีสารสนเทศ' }),
    ]);

    expect(rows).toHaveLength(2);
    expect(rows.map((row) => row.label)).toEqual(['วิชาบังคับ', 'วิชาบังคับ']);
    expect(rows.map((row) => row.hint)).toEqual(['วิทยาการคอมพิวเตอร์', 'เทคโนโลยีสารสนเทศ']);
  });

  it('returns an empty list for no courses', () => {
    expect(countCoursesByCategory([])).toEqual([]);
  });
});

describe('tally / toCountItems', () => {
  it('counts each key and lists them as bar rows', () => {
    const counts = new Map<string, number>();
    for (const rank of ['อาจารย์', 'ผู้ช่วยศาสตราจารย์', 'อาจารย์']) tally(counts, rank);

    expect(toCountItems(counts)).toEqual([
      { label: 'อาจารย์', value: 2 },
      { label: 'ผู้ช่วยศาสตราจารย์', value: 1 },
    ]);
  });

  it('returns no rows for an empty map', () => {
    expect(toCountItems(new Map())).toEqual([]);
  });
});
