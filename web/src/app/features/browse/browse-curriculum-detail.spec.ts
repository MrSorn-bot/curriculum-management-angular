import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { BrowseCurriculumDetail } from './browse-curriculum-detail';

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

describe('BrowseCurriculumDetail load errors', () => {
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
    const fixture = TestBed.createComponent(BrowseCurriculumDetail);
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

    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'ไม่สามารถโหลดรายละเอียดหลักสูตรได้',
    );
    expect(el.querySelector('app-breadcrumb')).not.toBeNull();
  });
});

const CURRICULUM = {
  curriculumId: 5,
  curriculumCode: 'CS65',
  curriculumNameTh: 'วิทยาการคอมพิวเตอร์ 2565',
  curriculumNameEn: 'Computer Science 2022',
  curriculumYear: 2565,
  startAcademicYear: 2566,
  degreeLevel: 'BACHELOR',
  degreeNameTh: 'วิทยาศาสตรบัณฑิต',
  degreeAbbrTh: 'วท.บ.',
  councilApprovalDate: null,
  description: null,
};

const major = (majorId: number, majorNameTh: string) => ({
  majorId,
  curriculumId: 5,
  majorNameTh,
  majorNameEn: `${majorNameTh} (EN)`,
  minTotalCredits: 120,
  description: null,
  tqf2FilePaths: null,
  careerFilePaths: null,
});

const group = (componentGroupId: number, type: string, name: string, minCredits: number) => ({
  componentGroupId,
  componentTypeNameTh: type,
  groupTypeNameTh: name,
  minCredits,
  isFreeElective: false,
});

const TRANSFER = {
  curriculumTransferId: 3,
  oldCurriculumCode: 'CS60',
  oldCurriculumYear: 2560,
  newCurriculumCode: 'CS65',
  newCurriculumYear: 2565,
  comparisonFilePaths: null,
  coursePairCount: 12,
};

const paged = (data: object[]) => ({
  pageIndex: 1,
  pageSize: 100,
  totalCount: data.length,
  totalPages: 1,
  data,
});

describe('BrowseCurriculumDetail loaded', () => {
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

  /** Fake API: two majors; major 5 has two groups, major 6 none; one comparison, found both ways. */
  async function answer(fixture: { whenStable(): Promise<unknown> }): Promise<void> {
    for (let round = 0; round < 20; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      let pending = http.match(() => true);
      if (!pending.length) {
        // The structure is requested only after change detection sees the loaded majors.
        // whenStable() would wait on that request itself, so run change detection directly.
        TestBed.tick();
        pending = http.match(() => true);
        if (!pending.length) break;
      }
      for (const req of pending) {
        const { url, params } = req.request;
        if (url === '/api/Curriculums/5') req.flush(CURRICULUM);
        else if (url === '/api/Majors')
          req.flush(paged([major(5, 'วิทยาการข้อมูล'), major(6, 'ความมั่นคงไซเบอร์')]));
        else if (url === '/api/CurriculumTransfers') req.flush(paged([TRANSFER]));
        else if (url === '/api/ComponentGroups')
          req.flush(
            paged(
              params.get('majorId') === '5'
                ? [
                    group(11, 'หมวดวิชาเฉพาะ', 'วิชาแกน', 30),
                    group(12, 'หมวดวิชาศึกษาทั่วไป', 'กลุ่มภาษา', 10),
                  ]
                : [],
            ),
          );
        else if (url === '/api/ComponentCourses')
          req.flush(
            paged(
              params.get('componentGroupId') === '11'
                ? [
                    {
                      courseId: 1,
                      courseCode: 'CS101',
                      courseType: 0,
                      courseNameTh: 'การเขียนโปรแกรม',
                      courseNameEn: 'Programming',
                      credit: 3,
                      lectureHours: 2,
                      practiceHours: 2,
                      selfStudyHours: 5,
                    },
                  ]
                : [],
            ),
          );
        else throw new Error(`Unexpected request ${url}`);
      }
    }
    await fixture.whenStable();
  }

  async function render(majorId?: string) {
    const fixture = TestBed.createComponent(BrowseCurriculumDetail);
    fixture.componentRef.setInput('id', '5');
    if (majorId) fixture.componentRef.setInput('majorId', majorId);
    fixture.detectChanges();
    await answer(fixture);
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('shows the curriculum header and picks the first major', async () => {
    const { el } = await render();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('h1'))).toBe('วิทยาการคอมพิวเตอร์ 2565');
    const header = text(el.querySelector('header'));
    expect(header).toContain('CS65');
    expect(header).toContain('ปีหลักสูตร / เริ่มใช้ พ.ศ. 2565 / 2566');
    expect(header).toContain('ระดับ ปริญญาตรี');
    expect(header).toContain('ชื่อปริญญา วิทยาศาสตรบัณฑิต (วท.บ.)');
    expect(text(el.querySelector('app-breadcrumb'))).toContain('วิทยาการคอมพิวเตอร์ 2565');

    const pressed = [...el.querySelectorAll('nav button[aria-pressed="true"]')].map(text);
    expect(pressed).toEqual(['วิทยาการข้อมูล']);
    expect(text(el.querySelector('section[aria-labelledby="bcd-major"]'))).toContain(
      'หน่วยกิตรวมไม่น้อยกว่า 120 หน่วยกิต',
    );
  });

  it('groups the structure by component and lists a group courses when opened', async () => {
    const { fixture, el } = await render();

    const components = [...el.querySelectorAll('section[aria-labelledby="bcd-structure"] article')];
    expect(components.map((c) => text(c.querySelector('h3')))).toEqual([
      'หมวดวิชาเฉพาะ ไม่น้อยกว่า 30 หน่วยกิต',
      'หมวดวิชาศึกษาทั่วไป ไม่น้อยกว่า 10 หน่วยกิต',
    ]);
    expect(el.querySelector('app-pie-chart')).not.toBeNull();

    // The first component starts open, so its groups can be opened straight away.
    expect(el.querySelector('#comp-panel-0')).not.toBeNull();
    expect(el.querySelector('#comp-panel-1')).toBeNull();
    (el.querySelector('button[aria-controls="group-panel-11"]') as HTMLButtonElement).click();
    await fixture.whenStable();

    const rows = [...el.querySelectorAll('#group-panel-11 tbody tr')].map(text);
    expect(rows).toEqual(['CS101 การเขียนโปรแกรม Programming 3(2-2-5)']);
    expect(text(el.querySelector('#group-panel-11'))).toContain('รวม 3 หน่วยกิตในกลุ่ม');
    expect(el.querySelector('#comp-panel-0')).not.toBeNull();
  });

  it('closes the first component with one click and opens another', async () => {
    const { fixture, el } = await render();
    const header = (index: number) =>
      el.querySelector(`button[aria-controls="comp-panel-${index}"]`) as HTMLButtonElement;

    expect(header(0).getAttribute('aria-expanded')).toBe('true');
    header(0).click();
    await fixture.whenStable();
    expect(header(0).getAttribute('aria-expanded')).toBe('false');
    expect(el.querySelector('#comp-panel-0')).toBeNull();

    header(1).click();
    await fixture.whenStable();
    expect(el.querySelector('#comp-panel-1')).not.toBeNull();
    expect(el.querySelector('#comp-panel-0')).toBeNull();
  });

  it('opens the major given in ?majorId=', async () => {
    const { el } = await render('6');

    const pressed = [...el.querySelectorAll('nav button[aria-pressed="true"]')].map(text);
    expect(pressed).toEqual(['ความมั่นคงไซเบอร์']);
    expect(el.querySelector('section[aria-labelledby="bcd-structure"] article')).toBeNull();
    expect(text(el.querySelector('section[aria-labelledby="bcd-chart"]'))).toContain(
      'ยังไม่มีข้อมูลหน่วยกิต',
    );
  });

  it('lists a related comparison once even when found as both old and new', async () => {
    const { el } = await render();

    const section = el.querySelector('section[aria-labelledby="bcd-transfers"]');
    expect(section?.querySelectorAll('a')).toHaveLength(1);
    expect(text(section)).toContain('CS60 (2560) → CS65 (2565)');
    expect(text(section)).toContain('ไม่มีไฟล์แนบ');
    expect(section?.querySelector('a')?.getAttribute('href')).toBe('/browse/course-comparisons/3');
  });
});
