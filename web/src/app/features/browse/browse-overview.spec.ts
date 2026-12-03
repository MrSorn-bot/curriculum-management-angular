import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { BrowseOverview } from './browse-overview';

/** A fake API record: only the fields the fake filters on are typed. */
interface Row {
  status?: string;
  courseType?: number;
  [field: string]: unknown;
}

interface FakeData {
  Curriculums: Row[];
  Majors: Row[];
  Courses: Row[];
  Lecturers: Row[];
  LecturerMajorRoles: Row[];
  CurriculumTransfers: Row[];
  'ShortCourseTransfers/sources': Row[];
}

const curriculum = (
  id: number,
  code: string,
  degreeLevel: string,
  year: number,
  status = 'ACTIVE',
) => ({
  curriculumId: id,
  curriculumCode: code,
  curriculumNameTh: `หลักสูตร ${code}`,
  curriculumYear: year,
  degreeLevel,
  status,
});

const major = (majorId: number, curriculumId: number) => ({
  majorId,
  curriculumId,
  majorMasterId: 1,
  status: 'ACTIVE',
});

const course = (id: number, courseType: number, categoryId: number, categoryName: string) => ({
  courseId: id,
  courseType,
  courseCategoryId: categoryId,
  courseCategoryNameTh: categoryName,
  majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
  status: 'ACTIVE',
});

const role = (
  lecturerId: number,
  majorId: number,
  roleType: string,
  academicRank: string | null,
  lecturerStatus = 'ACTIVE',
) => ({
  lecturerId,
  majorId,
  majorNameTh: majorId === 11 ? 'วิทยาการคอมพิวเตอร์' : 'เทคโนโลยีสารสนเทศ',
  curriculumId: majorId === 11 ? 1 : 2,
  curriculumCode: majorId === 11 ? 'CS65' : 'IT67',
  roleType,
  academicRank,
  lecturerStatus,
});

const transfer = (id: number) => ({
  curriculumTransferId: id,
  oldCurriculumCode: `OLD${id}`,
  oldCurriculumYear: 2560,
  newCurriculumCode: `NEW${id}`,
  newCurriculumYear: 2565,
  coursePairCount: id * 2,
  status: 'ACTIVE',
});

function sampleData(): FakeData {
  return {
    Curriculums: [
      curriculum(1, 'CS65', 'BACHELOR', 2565),
      curriculum(2, 'IT67', 'BACHELOR', 2567),
      curriculum(3, 'MCS66', 'MASTER', 2566),
      curriculum(4, 'OLD60', 'BACHELOR', 2560, 'INACTIVE'),
    ],
    Majors: [major(11, 1), major(12, 1), major(13, 2)],
    Courses: [
      course(1, 0, 10, 'วิชาบังคับ'),
      course(2, 0, 10, 'วิชาบังคับ'),
      course(3, 2, 11, 'ฝึกงาน'),
      course(4, 1, 12, 'ระยะสั้น'),
    ],
    Lecturers: [{ status: 'ACTIVE' }, { status: 'ACTIVE' }, { status: 'INACTIVE' }],
    LecturerMajorRoles: [
      // Lecturer 1 holds two roles in one major: still one person there.
      role(1, 11, 'อาจารย์ผู้รับผิดชอบหลักสูตร', 'ผู้ช่วยศาสตราจารย์'),
      role(1, 11, 'อาจารย์ผู้สอน', 'ผู้ช่วยศาสตราจารย์'),
      role(2, 11, 'อาจารย์ประจำหลักสูตร', null),
      role(3, 13, 'อาจารย์ผู้สอน', 'อาจารย์'),
      role(4, 11, 'อาจารย์ผู้สอน', 'อาจารย์', 'INACTIVE'),
    ],
    CurriculumTransfers: [transfer(1), transfer(2), transfer(3), transfer(4)],
    'ShortCourseTransfers/sources': Array.from({ length: 7 }, () => ({ status: 'ACTIVE' })),
  };
}

/** Answers like the real API: honours status/courseType filters and pages the result. */
function respond(req: TestRequest, data: FakeData, failing: Set<string>): void {
  const path = req.request.url.replace(/^\/api\//, '') as keyof FakeData;
  if (failing.has(path)) {
    req.flush({ title: 'error' }, { status: 500, statusText: 'Server Error' });
    return;
  }
  const params = req.request.params;
  const status = params.get('status');
  const courseType = params.get('courseType');
  const excludeShort = params.get('excludeShortCourses') === 'true';

  const rows = (data[path] ?? []).filter(
    (row) =>
      (!status || row.status === status) &&
      (courseType === null || row.courseType === Number(courseType)) &&
      (!excludeShort || row.courseType !== 1),
  );
  const pageIndex = Number(params.get('pageIndex') ?? 1);
  const pageSize = Number(params.get('pageSize') ?? 20);
  req.flush({
    pageIndex,
    pageSize,
    totalCount: rows.length,
    totalPages: Math.max(1, Math.ceil(rows.length / pageSize)),
    data: rows.slice((pageIndex - 1) * pageSize, pageIndex * pageSize),
  });
}

describe('BrowseOverview', () => {
  let fixture: ComponentFixture<BrowseOverview>;
  let http: HttpTestingController;
  /** Every request the component made during `load()`. */
  let seen: TestRequest[];

  beforeEach(() => {
    seen = [];
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Answers requests until none are left; fetchAllPages asks for later pages one at a time. */
  async function load(data = sampleData(), failing: string[] = []): Promise<HTMLElement> {
    fixture = TestBed.createComponent(BrowseOverview);
    fixture.detectChanges();
    const failingSet = new Set(failing);
    for (let round = 0; round < 50; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (pending.length === 0) break;
      seen.push(...pending);
      for (const req of pending) respond(req, data, failingSet);
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  /** Visible text with one space between elements (Angular strips whitespace between tags). */
  const text = (el: Element | null | undefined) => {
    if (!el) return undefined;
    const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) {
      const part = walker.currentNode.textContent?.replace(/\s+/g, ' ').trim();
      if (part) parts.push(part);
    }
    return parts.join(' ');
  };
  const section = (el: HTMLElement, headingId: string) =>
    el.querySelector(`[aria-labelledby="${headingId}"]`) as HTMLElement;

  it('shows ACTIVE-only counts on the summary cards', async () => {
    const el = await load();

    const cards = [...el.querySelectorAll('article')].map(text);
    expect(cards).toEqual(['หลักสูตร 3', 'วิชาเอก 3', 'รายวิชา 3', 'หลักสูตรระยะสั้น 1', 'อาจารย์ 2']);
  });

  it('asks the API for ACTIVE records only', async () => {
    await load();

    // Lecturer roles carry the lecturer's status instead, filtered in the component.
    const withoutStatus = seen
      .filter((req) => !req.request.url.endsWith('LecturerMajorRoles'))
      .filter((req) => req.request.params.get('status') !== 'ACTIVE')
      .map((req) => req.request.urlWithParams);
    expect(withoutStatus).toEqual([]);
  });

  it('reads every page, so totals are not capped at one page', async () => {
    const data = sampleData();
    data.CurriculumTransfers = Array.from({ length: 450 }, (_, i) => transfer(i + 1));
    const el = await load(data);

    const pages = seen.filter((req) => req.request.url.endsWith('CurriculumTransfers'));
    expect(pages.map((req) => req.request.params.get('pageIndex'))).toEqual(['1', '2', '3']);
    expect(text(section(el, 'ov-comparison-heading')?.querySelector('dl'))).toContain(
      'เอกสารเทียบหลักสูตร 450',
    );
  });

  it('groups open curricula by degree, newest first, with their major count and link', async () => {
    const el = await load();
    const box = section(el, 'ov-curriculum-heading');

    expect([...box.querySelectorAll('h3')].map(text)).toEqual([
      'ปริญญาตรี · 2 หลักสูตร',
      'ปริญญาโท · 1 หลักสูตร',
    ]);
    const links = [...box.querySelectorAll<HTMLAnchorElement>('li a')];
    expect(links.map((a) => text(a))).toEqual([
      'IT67 หลักสูตร IT67 ปี 2567 · 1 วิชาเอก',
      'CS65 หลักสูตร CS65 ปี 2565 · 2 วิชาเอก',
      'MCS66 หลักสูตร MCS66 ปี 2566 · 0 วิชาเอก',
    ]);
    expect(links[1].getAttribute('href')).toBe('/browse/curriculums/1');
    expect(text(box)).not.toContain('OLD60');
  });

  it('shows course share by type and by category', async () => {
    const el = await load();
    const box = section(el, 'ov-course-heading');

    expect(text(box.querySelector('figcaption'))).toContain('ปกติ 2 วิชา 50%');
    expect(text(box.querySelector('figcaption'))).toContain('ระยะสั้น 1 วิชา 25%');
    const bars = [...box.querySelectorAll('app-bar-list li')].map(text);
    expect(bars[0]).toBe('วิชาบังคับ · วิทยาการคอมพิวเตอร์ 2 วิชา');
  });

  it('counts each active lecturer once per major across every major by default', async () => {
    const el = await load();
    const box = section(el, 'ov-lecturer-heading');

    expect(text(box)).toContain('อาจารย์ทั้งหมด 3 คน');
    expect([...box.querySelectorAll('app-bar-list li')].map(text)).toEqual([
      'วิทยาการคอมพิวเตอร์ · CS65 2 คน',
      'เทคโนโลยีสารสนเทศ · IT67 1 คน',
    ]);
  });

  it('breaks one major down by role and academic rank when it is selected', async () => {
    const el = await load();
    const box = section(el, 'ov-lecturer-heading');
    const select = box.querySelector('select') as HTMLSelectElement;

    expect([...select.options].map((o) => o.textContent?.trim())).toEqual([
      'ทุกวิชาเอก',
      'เทคโนโลยีสารสนเทศ · IT67',
      'วิทยาการคอมพิวเตอร์ · CS65',
    ]);

    select.value = '11';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(text(box)).toContain('อาจารย์ในวิชาเอกนี้ 2 คน');
    const lists = box.querySelectorAll('app-bar-list');
    expect([...lists[0].querySelectorAll('li')].map(text).sort()).toEqual(
      ['อาจารย์ผู้รับผิดชอบหลักสูตร 1 คน', 'อาจารย์ประจำหลักสูตร 1 คน', 'อาจารย์ผู้สอน 1 คน'].sort(),
    );
    expect([...lists[1].querySelectorAll('li')].map(text).sort()).toEqual(
      ['ผู้ช่วยศาสตราจารย์ 1 คน', 'ไม่ระบุ 1 คน'].sort(),
    );
    const link = box.querySelector<HTMLAnchorElement>('a[href^="/browse/lecturers"]');
    expect(link?.getAttribute('href')).toBe('/browse/lecturers?curriculumId=1&majorId=11');
  });

  it('goes back to every major when "ทุกวิชาเอก" is chosen again', async () => {
    const el = await load();
    const box = section(el, 'ov-lecturer-heading');
    const select = box.querySelector('select') as HTMLSelectElement;

    select.value = '11';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    select.value = '';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(text(box)).toContain('อาจารย์ทั้งหมด 3 คน');
    expect(box.querySelector('a[href^="/browse/lecturers"]')?.getAttribute('href')).toBe(
      '/browse/lecturers',
    );
  });

  it('shows the three newest comparison documents and the short-course count', async () => {
    const el = await load();
    const box = section(el, 'ov-comparison-heading');

    expect(text(box.querySelector('dl'))).toContain('เอกสารเทียบหลักสูตร 4');
    expect(text(box.querySelector('dl'))).toContain('หลักสูตรระยะสั้นที่เทียบโอนได้ 7');
    expect([...box.querySelectorAll('ul li')].map(text)).toEqual([
      'OLD4 (2560) → NEW4 (2565) · 8 คู่รายวิชา',
      'OLD3 (2560) → NEW3 (2565) · 6 คู่รายวิชา',
      'OLD2 (2560) → NEW2 (2565) · 4 คู่รายวิชา',
    ]);
  });

  it('only blanks the parts that depend on a failing endpoint', async () => {
    const el = await load(sampleData(), ['Majors']);

    const cards = [...el.querySelectorAll('article')].map(text);
    expect(cards[1]).toBe('วิชาเอก -');
    expect(cards[0]).toBe('หลักสูตร 3');
    expect(text(el)).toContain('ตัวเลขบางรายการยังโหลดไม่สำเร็จ');
    expect(text(section(el, 'ov-curriculum-heading'))).toContain('โหลดรายการหลักสูตรไม่สำเร็จ');
    expect(text(section(el, 'ov-lecturer-heading'))).toContain('อาจารย์ทั้งหมด 3 คน');
    expect(text(section(el, 'ov-comparison-heading'))).toContain('OLD4');
  });

  it('says there is no data instead of drawing empty charts', async () => {
    const empty: FakeData = {
      Curriculums: [],
      Majors: [],
      Courses: [],
      Lecturers: [],
      LecturerMajorRoles: [],
      CurriculumTransfers: [],
      'ShortCourseTransfers/sources': [],
    };
    const el = await load(empty);

    expect(text(section(el, 'ov-curriculum-heading'))).toContain('ยังไม่มีข้อมูล');
    expect(text(section(el, 'ov-course-heading'))).toContain('ยังไม่มีข้อมูล');
    expect(section(el, 'ov-course-heading').querySelector('app-pie-chart')).toBeNull();
    expect(text(section(el, 'ov-lecturer-heading'))).toContain('ยังไม่มีข้อมูล');
    expect(text(section(el, 'ov-comparison-heading'))).toContain('ยังไม่มีเอกสารเทียบหลักสูตร');
  });
});
