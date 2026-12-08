import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';

import { ToastService } from '../../core/ui/toast.service';

import { ComponentCourseForm } from './component-course-form';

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

describe('ComponentCourseForm load errors', () => {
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
    const fixture = TestBed.createComponent(ComponentCourseForm);
    fixture.componentRef.setInput('componentGroupId', '5');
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
      'ไม่สามารถโหลดข้อมูลสำหรับเลือกรายวิชาได้',
    );
    expect(el.querySelector('h1')).not.toBeNull();
  });
});

@Component({ template: 'group courses' })
class GroupCoursesStub {}

const course = (
  courseId: number,
  courseCode: string,
  courseNameTh: string,
  overrides: Record<string, unknown> = {},
) => ({
  courseId,
  courseCode,
  courseNameTh,
  courseNameEn: null,
  courseType: 0,
  credit: 3,
  courseYear: 2565,
  majorMasterId: 1,
  majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
  status: 'ACTIVE',
  ...overrides,
});

const COURSES = [
  course(1, 'CS101', 'การเขียนโปรแกรม'),
  course(2, 'CS102', 'โครงสร้างข้อมูล', { courseYear: 2560 }),
  course(3, 'MA101', 'แคลคูลัส', { majorMasterId: 2, majorMasterNameTh: 'คณิตศาสตร์' }),
  course(4, 'SC01', 'หลักสูตรระยะสั้น', { courseType: 1 }),
];

const paged = (data: object[]) => ({
  pageIndex: 1,
  pageSize: 500,
  totalCount: data.length,
  totalPages: 1,
  data,
});

describe('ComponentCourseForm loaded', () => {
  let http: HttpTestingController;
  let posted: unknown[];

  beforeEach(() => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'component-groups/:id/courses', component: GroupCoursesStub }]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    posted = [];
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  const tick = (ms = 0) => new Promise((resolve) => setTimeout(resolve, ms));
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

  /** Fake API: group 5 needs 9 credits and already holds CS101. */
  async function answer(): Promise<void> {
    for (let round = 0; round < 20; round++) {
      await tick();
      const pending = http.match(() => true);
      if (!pending.length) return;
      for (const req of pending) {
        const { method, url } = req.request;
        if (url === '/api/ComponentGroups/5')
          req.flush({
            componentGroupId: 5,
            majorNameTh: 'วิทยาการข้อมูล',
            groupTypeNameTh: 'วิชาแกน',
            minCredits: 9,
          });
        else if (url === '/api/Courses') req.flush(paged(COURSES));
        else if (url === '/api/MajorMasters')
          req.flush(
            paged([
              { majorMasterId: 1, nameTh: 'วิทยาการคอมพิวเตอร์' },
              { majorMasterId: 2, nameTh: 'คณิตศาสตร์' },
            ]),
          );
        else if (url === '/api/ComponentCourses' && method === 'GET')
          req.flush(paged([{ componentCourseId: 1, courseId: 1, credit: 3 }]));
        else if (url === '/api/ComponentCourses' && method === 'POST') {
          posted.push(req.request.body);
          req.flush({});
        } else throw new Error(`Unexpected ${method} ${url}`);
      }
    }
  }

  async function render() {
    const fixture = TestBed.createComponent(ComponentCourseForm);
    fixture.componentRef.setInput('componentGroupId', '5');
    fixture.detectChanges();
    await answer();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const rows = () =>
      [...el.querySelectorAll('table[aria-label="รายวิชาที่เลือกได้"] tbody tr')].map((r) =>
        text(r.querySelector('td:nth-child(2)')),
      );
    const summary = () => text(el.querySelector('[aria-live="polite"]'));
    return { fixture, el, rows, summary };
  }

  it('shows the group, its credits and only the courses not yet in it', async () => {
    const { el, rows, summary } = await render();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('.page-subtitle'))).toBe('วิทยาการข้อมูล / วิชาแกน');
    expect(summary()).toBe('หน่วยกิตขั้นต่ำ 9 มีอยู่แล้ว 3 เลือกเพิ่ม 0 (0 วิชา) ยังขาด 6 หน่วยกิต');
    // CS101 is already in the group and SC01 is a short course.
    expect(rows()).toEqual(['CS102', 'MA101']);
    const years = [...el.querySelectorAll('#ccf-year option')].map((o) => text(o));
    expect(years).toEqual(['ทุกปี', '2565', '2560']);
    expect([...el.querySelectorAll('#ccf-master option')].map((o) => text(o))).toEqual([
      'ทั้งหมด',
      'วิทยาการคอมพิวเตอร์',
      'คณิตศาสตร์',
    ]);
  });

  it('shows courses already in the group as checked and locked when asked', async () => {
    const { fixture, el, rows } = await render();

    const onlyAvailable = el.querySelector('input[type="checkbox"]') as HTMLInputElement;
    onlyAvailable.click();
    await fixture.whenStable();

    expect(rows()).toEqual(['CS101', 'CS102', 'MA101']);
    const added = el.querySelector('#ccf-1') as HTMLInputElement;
    expect(added.checked).toBe(true);
    expect(added.disabled).toBe(true);
    expect(text(el.querySelector('tbody tr'))).toContain('อยู่ในกลุ่มแล้ว');
  });

  it('filters by keyword after typing stops', async () => {
    const { fixture, el, rows } = await render();

    const search = el.querySelector('#ccf-search') as HTMLInputElement;
    search.value = 'แคลคูลัส';
    search.dispatchEvent(new Event('input'));
    await tick(350);
    await fixture.whenStable();

    expect(rows()).toEqual(['MA101']);
  });

  it('adds the selected courses, tracks credits and returns to the group', async () => {
    const { fixture, el, summary } = await render();
    const router = TestBed.inject(Router);

    for (const id of [2, 3]) (el.querySelector(`#ccf-${id}`) as HTMLInputElement).click();
    await fixture.whenStable();
    expect(summary()).toContain('เลือกเพิ่ม 6 (2 วิชา) ยังขาด 0 (ครบแล้ว)');

    const save = [...el.querySelectorAll('button')].find((b) => text(b) === 'เพิ่ม 2 รายวิชา');
    save?.click();
    await answer();
    await fixture.whenStable();

    expect(posted).toEqual([
      { componentGroupId: 5, courseId: 2 },
      { componentGroupId: 5, courseId: 3 },
    ]);
    expect(router.url).toBe('/component-groups/5/courses');
    expect(
      TestBed.inject(ToastService)
        .messages()
        .map((m) => m.message),
    ).toEqual(['เพิ่มรายวิชาเข้าสู่กลุ่มสำเร็จ 2 รายการ']);
  });
});
