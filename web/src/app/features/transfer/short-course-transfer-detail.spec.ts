import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { clearStoredAuth } from '../../core/auth/auth-storage';
import { ConfirmService } from '../../core/ui/confirm.service';

import { ShortCourseTransferDetail } from './short-course-transfer-detail';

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

describe('ShortCourseTransferDetail load errors', () => {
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
    const fixture = TestBed.createComponent(ShortCourseTransferDetail);
    fixture.componentRef.setInput('sourceCourseId', '5');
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
    expect(el.querySelector('h1')).not.toBeNull();
  });
});

const SOURCE = {
  courseId: 5,
  courseCode: 'SC101',
  courseNameTh: 'การวิเคราะห์ข้อมูลเบื้องต้น',
  courseType: 1,
};

const item = (id: number, targetCourseId: number, code: string, name: string, credits: number) => ({
  shortCourseTransferId: id,
  sourceCourseId: 5,
  targetCourseId,
  targetCourseCode: code,
  targetCourseNameTh: name,
  targetCourseCategoryNameTh: 'วิชาเอกเลือก',
  targetCourseMajorMasterNameTh: 'วิทยาการข้อมูล',
  targetCourseCredit: 3,
  transferCredits: credits,
  status: 'ACTIVE',
});

// Two rows point at the same course, so it counts once.
const ITEMS = [
  item(1, 20, 'DS201', 'สถิติสำหรับวิทยาการข้อมูล', 2),
  item(2, 21, 'DS202', 'การแสดงผลข้อมูล', 1),
  item(3, 21, 'DS202', 'การแสดงผลข้อมูล', 1),
];

describe('ShortCourseTransferDetail loaded', () => {
  let http: HttpTestingController;
  /** Every request answered so far, as "METHOD url?params". */
  let seen: string[];
  let source: object;

  beforeEach(() => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    seen = [];
    source = SOURCE;
  });

  afterEach(() => {
    http.verify();
    clearStoredAuth();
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

  async function answer(): Promise<void> {
    for (let round = 0; round < 20; round++) {
      await tick();
      let pending = http.match(() => true);
      if (!pending.length) {
        // A reload is requested only on the next change detection; whenStable() would wait on it.
        TestBed.tick();
        pending = http.match(() => true);
        if (!pending.length) return;
      }
      for (const req of pending) {
        const { method, url, urlWithParams } = req.request;
        seen.push(`${method} ${urlWithParams}`);
        if (url === '/api/Auth/login') req.flush(req.request.body);
        else if (url === '/api/Courses/5') req.flush(source);
        else if (url === '/api/ShortCourseTransfers')
          req.flush({ pageIndex: 1, pageSize: 100, totalCount: 3, totalPages: 1, data: ITEMS });
        else if (method === 'DELETE') req.flush(null);
        else throw new Error(`Unexpected ${method} ${urlWithParams}`);
      }
    }
  }

  async function signIn(role: string): Promise<void> {
    const login = TestBed.inject(AuthStore).login({
      userNameOrEmail: 'tester',
      password: 'x',
      rememberMe: false,
    });
    await tick();
    http
      .expectOne('/api/Auth/login')
      .flush({ token: 't', expiresAt: '', user: { userName: 'tester', roles: [role] } });
    await login;
  }

  async function render() {
    const fixture = TestBed.createComponent(ShortCourseTransferDetail);
    fixture.componentRef.setInput('sourceCourseId', '5');
    fixture.detectChanges();
    await answer();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const rows = () =>
      [...el.querySelectorAll('table[aria-label="รายวิชาที่เทียบโอนได้"] tbody tr')].map((r) => text(r));
    return { fixture, el, rows };
  }

  it('shows the short course, totals and the courses it transfers to', async () => {
    const { el, rows } = await render();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('h1'))).toBe('คลังหน่วยกิต: SC101 - การวิเคราะห์ข้อมูลเบื้องต้น');
    expect(text(el.querySelector('[aria-live="polite"]'))).toBe(
      'จำนวนรายวิชาที่เทียบได้ 2 รวมหน่วยกิตที่เทียบได้ 4',
    );
    expect(rows()[0]).toBe('DS201 - สถิติสำหรับวิทยาการข้อมูล วิชาเอกเลือก · วิทยาการข้อมูล 3 2 ใช้งาน');
    expect(rows()).toHaveLength(3);
    expect(el.querySelector('app-pdf-actions')).not.toBeNull();
    expect(
      seen.some(
        (r) =>
          r.startsWith('GET /api/ShortCourseTransfers?') &&
          r.includes('sourceCourseId=5') &&
          r.includes('sortBy=targetCourseNameTh'),
      ),
    ).toBe(true);
  });

  it('hides the management buttons from a visitor', async () => {
    const { el } = await render();

    const labels = [...el.querySelectorAll('button')].map((b) => text(b));
    expect(labels).not.toContain('แก้ไขหลักสูตร');
    expect(el.querySelector('button[aria-label^="ลบ "]')).toBeNull();
  });

  it('reloads the list with the chosen status', async () => {
    const { fixture, el } = await render();

    const status = el.querySelector('#sctdt-status') as HTMLSelectElement;
    status.value = 'INACTIVE';
    status.dispatchEvent(new Event('change'));
    await answer();
    await fixture.whenStable();

    expect(
      seen.some((r) => r.includes('ShortCourseTransfers?') && r.includes('status=INACTIVE')),
    ).toBe(true);
  });

  it('refuses a course that is not a short course', async () => {
    source = { ...SOURCE, courseType: 0 };
    const { el } = await render();

    expect(text(el.querySelector('[role="alert"]'))).toBe('รายการที่เลือกไม่ใช่หลักสูตร/รายวิชาระยะสั้น');
    expect(text(el.querySelector('h1'))).toBe('คลังหน่วยกิต: #5');
  });

  it('lets staff delete a row after confirming', async () => {
    await signIn('Staff');
    const { fixture, el } = await render();

    const labels = [...el.querySelectorAll('button')].map((b) => text(b));
    expect(labels).toContain('แก้ไขหลักสูตร');
    (
      el.querySelector('button[aria-label="ลบ DS201 - สถิติสำหรับวิทยาการข้อมูล"]') as HTMLButtonElement
    ).click();
    const confirm = TestBed.inject(ConfirmService);
    for (let i = 0; i < 20 && !confirm.current(); i++) await tick();
    confirm.settle(confirm.current()?.id ?? 0, true);
    await answer();
    await fixture.whenStable();

    expect(seen).toContain('DELETE /api/ShortCourseTransfers/1');
    // The list is fetched again after the delete.
    expect(seen.filter((r) => r.startsWith('GET /api/ShortCourseTransfers?'))).toHaveLength(2);
  });
});
