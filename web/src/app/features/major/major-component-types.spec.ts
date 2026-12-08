import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { MajorComponentTypes } from './major-component-types';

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

describe('MajorComponentTypes load errors', () => {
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
    const fixture = TestBed.createComponent(MajorComponentTypes);
    fixture.componentRef.setInput('majorId', '5');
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

    expect(el.querySelector('[role="alert"]')?.textContent?.trim()).toBe('ไม่พบข้อมูล');
    expect(el.querySelector('app-breadcrumb')).not.toBeNull();
  });
});

const paged = (data: object[]) => ({
  pageIndex: 1,
  pageSize: 500,
  totalCount: data.length,
  totalPages: 1,
  data,
});

const MAJOR = {
  majorId: 5,
  curriculumId: 2,
  majorNameTh: 'วิทยาการข้อมูล',
  tqf2FilePaths: 'uploads/majors/มคอ2.pdf',
  careerFilePaths: 'uploads/majors/อาชีพ.pdf',
};

// Out of order on purpose: the page sorts by sortOrder.
const TYPES = [
  { componentTypeId: 2, componentTypeNameTh: 'หมวดวิชาเฉพาะ', sortOrder: 2 },
  { componentTypeId: 1, componentTypeNameTh: 'หมวดวิชาศึกษาทั่วไป', sortOrder: 1 },
  { componentTypeId: 3, componentTypeNameTh: 'หมวดวิชาเลือกเสรี', sortOrder: 3 },
];

const GROUPS = [
  { componentGroupId: 11, componentTypeId: 2, minCredits: 30 },
  { componentGroupId: 12, componentTypeId: 2, minCredits: 54 },
  { componentGroupId: 13, componentTypeId: 1, minCredits: 30 },
];

describe('MajorComponentTypes loaded', () => {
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

  async function render() {
    const fixture = TestBed.createComponent(MajorComponentTypes);
    fixture.componentRef.setInput('majorId', '5');
    fixture.detectChanges();
    for (let round = 0; round < 10; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (!pending.length) break;
      for (const req of pending) {
        const { url, params } = req.request;
        if (url === '/api/Majors/5') req.flush(MAJOR);
        else if (url === '/api/ComponentTypes') req.flush(paged(TYPES));
        else if (url === '/api/ComponentGroups' && params.get('majorId') === '5')
          req.flush(paged(GROUPS));
        else throw new Error(`Unexpected ${req.request.urlWithParams}`);
      }
    }
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const cards = () => [...el.querySelectorAll('article')];
    return { fixture, el, cards };
  }

  it('shows the major, its totals and one card per type in order', async () => {
    const { el, cards } = await render();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('.page-subtitle'))).toContain('วิทยาการข้อมูล');
    expect(text(el.querySelector('section'))).toBe(
      'วิชาเอก / สาขา วิทยาการข้อมูล หมวดวิชา 3 หมวด กลุ่มวิชาที่กำหนดแล้ว 3 กลุ่ม',
    );
    expect(cards().map((c) => text(c.querySelector('h2')))).toEqual([
      'หมวดวิชาศึกษาทั่วไป',
      'หมวดวิชาเฉพาะ',
      'หมวดวิชาเลือกเสรี',
    ]);
    expect(text(cards()[1].querySelector('dl'))).toBe('กลุ่มวิชา 2 หน่วยกิตขั้นต่ำรวม 84');
    expect(text(cards()[2].querySelector('dl'))).toBe('กลุ่มวิชา 0 หน่วยกิตขั้นต่ำรวม 0');
    expect(cards()[1].querySelector('a')?.getAttribute('href')).toBe(
      '/majors/5/component-types/2/groups',
    );
  });

  it('links back to the curriculum majors and offers the structure PDF', async () => {
    const { el } = await render();

    const hrefs = [...el.querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(hrefs).toContain('/curriculums/2/majors');
    expect(el.querySelector('app-pdf-actions')).not.toBeNull();
    const docs = [...el.querySelectorAll('button')].find((b) => text(b).startsWith('เอกสารแนบ'));
    expect(text(docs)).toBe('เอกสารแนบสาขา (2)');
  });

  it('filters the types by name', async () => {
    const { fixture, el, cards } = await render();

    const search = el.querySelector('#mct-search') as HTMLInputElement;
    search.value = 'เฉพาะ';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(cards().map((c) => text(c.querySelector('h2')))).toEqual(['หมวดวิชาเฉพาะ']);
    search.value = 'ไม่มีหมวดนี้';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(cards()).toHaveLength(0);
    expect(text(el)).toContain('ไม่พบหมวดวิชา');
  });
});
