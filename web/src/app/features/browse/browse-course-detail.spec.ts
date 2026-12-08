import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { BrowseCourseDetail } from './browse-course-detail';

/** In-memory Web Storage: the test environment has no localStorage/sessionStorage. */
function memoryStorage(): Storage {
  const items = new Map<string, string>();
  return {
    get length() {
      return items.size;
    },
    clear: () => items.clear(),
    getItem: (key) => items.get(key) ?? null,
    key: (index) => [...items.keys()][index] ?? null,
    removeItem: (key) => void items.delete(key),
    setItem: (key, value) => void items.set(key, String(value)),
  };
}

describe('BrowseCourseDetail load errors', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  it('shows the error message instead of a blank page when the API fails', async () => {
    const fixture = TestBed.createComponent(BrowseCourseDetail);
    fixture.componentRef.setInput('id', '5');
    fixture.detectChanges();
    // Every request fails, as when the record does not exist.
    for (let round = 0; round < 10; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (!pending.length) break;
      for (const req of pending)
        req.flush({ message: 'ไม่พบข้อมูล' }, { status: 404, statusText: 'Not Found' });
    }
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe('ไม่สามารถโหลดรายละเอียดได้');
    expect(el.querySelector('app-breadcrumb')).not.toBeNull();
  });
});

function course(overrides: Record<string, unknown> = {}) {
  return {
    courseId: 5,
    courseCode: 'CS101',
    courseNameTh: 'การเขียนโปรแกรมเบื้องต้น',
    courseNameEn: 'Introduction to Programming',
    courseType: 0,
    courseYear: 2565,
    credit: 3,
    majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
    courseCategoryNameTh: 'วิชาเอกบังคับ',
    lectureHours: 2,
    practiceHours: 2,
    selfStudyHours: 5,
    descriptionTh: 'หลักการเขียนโปรแกรม',
    descriptionEn: null,
    status: 'ACTIVE',
    ...overrides,
  };
}

const transfer = {
  shortCourseTransferId: 1,
  sourceCourseId: 5,
  targetCourseId: 9,
  targetCourseCode: 'CS201',
  targetCourseNameTh: 'โครงสร้างข้อมูล',
  targetCourseNameEn: 'Data Structures',
  targetCourseCredit: 3,
  transferCredits: 2,
  status: 'ACTIVE',
};

describe('BrowseCourseDetail loaded', () => {
  let http: HttpTestingController;
  let seen: string[];

  beforeEach(() => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    seen = [];
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  /** Visible text with one space between elements (Angular strips whitespace between tags). */
  const text = (node: Element | null | undefined) => {
    if (!node) return '';
    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) {
      const part = walker.currentNode.textContent?.replace(/\s+/g, ' ').trim();
      if (part) parts.push(part);
    }
    return parts.join(' ');
  };

  async function render(
    inputs: Record<string, unknown>,
    body: object,
    transfers: object[] = [],
  ): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(BrowseCourseDetail);
    for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
    fixture.detectChanges();
    for (let round = 0; round < 10; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (!pending.length) break;
      for (const req of pending) {
        seen.push(req.request.urlWithParams);
        if (req.request.url === '/api/Courses/5') req.flush(body);
        else
          req.flush({
            pageIndex: 1,
            pageSize: 100,
            totalCount: transfers.length,
            totalPages: 1,
            data: transfers,
          });
      }
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the course name, code, details, hours and descriptions', async () => {
    const el = await render({ id: '5' }, course());

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('h1'))).toBe('การเขียนโปรแกรมเบื้องต้น');
    expect(text(el.querySelector('header'))).toContain('CS101');
    expect(text(el.querySelector('header'))).toContain('Introduction to Programming');
    const info = text(el.querySelector('section[aria-labelledby="bcdt-info"]'));
    expect(info).toContain('ปีรายวิชา 2565');
    expect(info).toContain('หน่วยกิต 3 หน่วยกิต');
    expect(info).toContain('วิทยาการคอมพิวเตอร์ · วิชาเอกบังคับ');
    expect(text(el.querySelector('section[aria-labelledby="bcdt-hours"]'))).toContain(
      '2 ทฤษฎี 2 ปฏิบัติ 5 ศึกษาด้วยตนเอง',
    );
    const desc = text(el.querySelector('section[aria-labelledby="bcdt-desc"]'));
    expect(desc).toContain('ภาษาไทย หลักการเขียนโปรแกรม');
    expect(desc).toContain('ภาษาอังกฤษ -');
    expect(text(el.querySelector('app-breadcrumb'))).toContain('การเขียนโปรแกรมเบื้องต้น');
    expect(el.querySelector('table')).toBeNull();
    expect(seen).toEqual(['/api/Courses/5']);
  });

  it('shows one hour count for an internship', async () => {
    const el = await render(
      { id: '5' },
      course({ courseType: 2, lectureHours: 0, practiceHours: 270, selfStudyHours: 0 }),
    );

    expect(text(el.querySelector('section[aria-labelledby="bcdt-info"]'))).toContain(
      'จำนวนชั่วโมงฝึกงาน 270 ชั่วโมง',
    );
    expect(el.querySelector('section[aria-labelledby="bcdt-hours"]')).toBeNull();
  });

  it('lists the credit transfers of a short course', async () => {
    const el = await render(
      { id: '5', shortCourse: true },
      course({ courseType: 1, courseCode: 'SC01' }),
      [transfer],
    );

    expect(text(el.querySelector('section[aria-labelledby="bcdt-info"]'))).toContain(
      'จำนวนชั่วโมงรวม 9 ชั่วโมง',
    );
    expect(text(el.querySelector('section[aria-labelledby="bcdt-info"]'))).not.toContain('หน่วยกิต');
    const rows = [...el.querySelectorAll('table[aria-label="รายละเอียดรายวิชา"] tbody tr')].map(text);
    expect(rows).toEqual(['CS201 โครงสร้างข้อมูล Data Structures 3 2 หน่วยกิต ใช้งาน']);
    expect(
      seen.some((url) => url.includes('ShortCourseTransfers') && url.includes('sourceCourseId=5')),
    ).toBe(true);
  });

  it('says when a short course has no credit transfers yet', async () => {
    const el = await render({ id: '5', shortCourse: true }, course({ courseType: 1 }));

    expect(text(el.querySelector('tbody'))).toBe('ยังไม่มีข้อมูลการเทียบหน่วยกิตสำหรับหลักสูตรระยะสั้นนี้');
  });

  it('does not show a regular course on the short course page', async () => {
    const el = await render({ id: '5', shortCourse: true }, course());

    expect(text(el.querySelector('[role="alert"]'))).toBe('ไม่พบข้อมูลในหมวดนี้');
    expect(el.querySelector('h1')).toBeNull();
  });
});
