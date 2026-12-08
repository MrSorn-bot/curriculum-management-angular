import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { AuthStore } from '../../core/auth/auth.store';
import { clearStoredAuth } from '../../core/auth/auth-storage';
import { ConfirmService } from '../../core/ui/confirm.service';
import { BrowseCourseComparisonDetail } from '../browse/browse-course-comparison-detail';
import { CurriculumTransferDetail } from './curriculum-transfer-detail';

@Component({ template: 'list' })
class ListStub {}

const HASHED = 'uploads/transfers/0123456789abcdef0123456789abcdef_ผลการเทียบ.pdf';

function transfer(status = 'ACTIVE') {
  return {
    curriculumTransferId: 7,
    oldCurriculumId: 1,
    oldCurriculumCode: 'CS60',
    oldCurriculumNameTh: 'วิทยาการคอมพิวเตอร์ 2560',
    oldCurriculumYear: 2560,
    newCurriculumId: 2,
    newCurriculumCode: 'CS65',
    newCurriculumNameTh: 'วิทยาการคอมพิวเตอร์ 2565',
    newCurriculumYear: 2565,
    comparisonFilePaths: `${HASHED}|uploads/transfers/ภาคผนวก.pdf`,
    coursePairCount: 4,
    status,
  };
}

const PAGED_EMPTY = { pageIndex: 1, pageSize: 100, totalCount: 0, totalPages: 1, data: [] };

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

describe('CurriculumTransferDetail', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  let router: Router;
  /** Every request answered so far, as "METHOD url". */
  let seen: string[];
  let detail: () => object | number;

  beforeEach(async () => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(
          [
            { path: 'curriculum-transfers', component: ListStub },
            { path: 'curriculum-transfers/:transferId', component: CurriculumTransferDetail },
            { path: 'browse/course-comparisons/:id', component: BrowseCourseComparisonDetail },
          ],
          withComponentInputBinding(),
        ),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    seen = [];
    detail = () => transfer();
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => {
    http.verify();
    clearStoredAuth();
    vi.unstubAllGlobals();
  });

  const tick = () => new Promise((resolve) => setTimeout(resolve));

  /** Fake API: the detail (or an HTTP status from `detail`), no pairs, no curricula. */
  async function answer(): Promise<void> {
    for (let i = 0; i < 20; i++) {
      await tick();
      const pending = http.match(() => true);
      if (!pending.length) return;
      for (const req of pending) {
        const { method, url } = req.request;
        seen.push(`${method} ${req.request.urlWithParams}`);
        if (url === '/api/Auth/login') req.flush(req.request.body);
        else if (url === '/api/CurriculumTransfers/7' && method === 'GET') {
          const body = detail();
          if (typeof body === 'number')
            req.flush({ message: 'ไม่พบข้อมูล' }, { status: body, statusText: 'x' });
          else req.flush(body);
        } else if (url === '/api/Curriculums') req.flush(PAGED_EMPTY);
        else if (url.endsWith('/course-options')) req.flush({ oldCourses: [], newCourses: [] });
        else if (url.endsWith('/files')) req.flush({ ...transfer(), comparisonFilePaths: HASHED });
        else if (method === 'DELETE') req.flush(null);
        else req.flush([]);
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

  async function open(url: string): Promise<HTMLElement> {
    const navigation = harness.navigateByUrl(url);
    await answer();
    await navigation;
    await answer();
    await harness.fixture.whenStable();
    return harness.routeNativeElement as HTMLElement;
  }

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
  const buttons = (el: HTMLElement) => [...el.querySelectorAll('button')].map((b) => text(b));

  async function confirmNext(yes: boolean): Promise<void> {
    const confirm = TestBed.inject(ConfirmService);
    for (let i = 0; i < 20 && !confirm.current(); i++) await tick();
    confirm.settle(confirm.current()?.id ?? 0, yes);
    await answer();
    await harness.fixture.whenStable();
  }

  it('shows both curricula, the pair count, status and attached files for staff', async () => {
    await signIn('Staff');
    const el = await open('/curriculum-transfers/7');

    expect(text(el.querySelector('h1'))).toBe('CS60 (2560) → CS65 (2565)');
    const curricula = text(el.querySelector('section[aria-label="หลักสูตรที่เทียบ"]'));
    expect(curricula).toContain('หลักสูตรเก่า วิทยาการคอมพิวเตอร์ 2560 CS60 · พ.ศ. 2560');
    expect(curricula).toContain('คู่รายวิชา 4');
    expect(curricula).toContain('สถานะ ใช้งาน');
    // The 32-hex prefix the backend adds to stored files is hidden.
    expect(text(el.querySelector('section[aria-labelledby="ctd-files"]'))).toContain(
      'เอกสารผลการเทียบ (2)',
    );
    expect(el.querySelector('[title="ผลการเทียบ.pdf"]')).not.toBeNull();
    expect(buttons(el)).toContain('แก้ไข / แนบไฟล์');
    expect(seen).toContain('GET /api/CurriculumTransfers/7/course-options');
  });

  it('is read-only on the browsing site, with a breadcrumb and no management calls', async () => {
    await signIn('Staff');
    const el = await open('/browse/course-comparisons/7');

    expect(el.querySelector('app-breadcrumb')).not.toBeNull();
    expect(buttons(el)).not.toContain('แก้ไข / แนบไฟล์');
    expect(buttons(el).some((b) => b === 'ลบ')).toBe(false);
    expect(text(el)).not.toContain('สถานะ');
    expect(el.querySelector('a.btn')?.getAttribute('href')).toBe('/browse/course-comparisons');
    expect(seen.some((r) => r.includes('course-options') || r.includes('/api/Curriculums'))).toBe(
      false,
    );
  });

  it('does not show an inactive comparison on the browsing site', async () => {
    detail = () => transfer('INACTIVE');
    const el = await open('/browse/course-comparisons/7');

    expect(text(el.querySelector('[role="alert"]'))).toBe('ไม่พบเอกสารการเทียบหลักสูตรนี้');
    expect(el.querySelector('section[aria-label="หลักสูตรที่เทียบ"]')).toBeNull();
  });

  it('rejects an id that is not a number without calling the API', async () => {
    const el = await open('/curriculum-transfers/abc');

    expect(text(el.querySelector('[role="alert"]'))).toBe('เลขอ้างอิงการเทียบหลักสูตรไม่ถูกต้อง');
    expect(seen.filter((r) => r.includes('CurriculumTransfers'))).toEqual([]);
    expect(el.querySelector('a.btn')?.getAttribute('href')).toBe('/curriculum-transfers');
  });

  it('shows the API message when the comparison does not exist', async () => {
    detail = () => 404;
    const el = await open('/curriculum-transfers/7');

    expect(text(el.querySelector('[role="alert"]'))).toBe('ไม่พบข้อมูล');
  });

  it('hides management buttons from a plain user on the management route', async () => {
    await signIn('User');
    const el = await open('/curriculum-transfers/7');

    expect(buttons(el)).not.toContain('แก้ไข / แนบไฟล์');
    expect(el.querySelector('button[aria-label^="ลบ "]')).toBeNull();
  });

  it('pairs automatically once and drops ?autoPair from the URL', async () => {
    await signIn('Staff');
    await open('/curriculum-transfers/7?autoPair=1');

    expect(router.url).toBe('/curriculum-transfers/7');
    expect(text(harness.routeNativeElement)).toContain('ไม่พบรายวิชาที่เหมือนกันให้จับคู่อัตโนมัติ');
  });

  it('deletes the comparison after confirming and returns to the list', async () => {
    await signIn('Staff');
    const el = await open('/curriculum-transfers/7');

    [...el.querySelectorAll('button')].find((b) => text(b) === 'ลบ')?.click();
    await confirmNext(true);

    expect(seen).toContain('DELETE /api/CurriculumTransfers/7');
    expect(router.url).toBe('/curriculum-transfers');
  });

  it('keeps the comparison when the delete is cancelled', async () => {
    await signIn('Staff');
    const el = await open('/curriculum-transfers/7');

    [...el.querySelectorAll('button')].find((b) => text(b) === 'ลบ')?.click();
    await confirmNext(false);

    expect(seen.some((r) => r.startsWith('DELETE'))).toBe(false);
    expect(router.url).toBe('/curriculum-transfers/7');
  });

  it('removes one attached file after confirming and shows the updated list', async () => {
    await signIn('Staff');
    const el = await open('/curriculum-transfers/7');

    (el.querySelector('button[aria-label="ลบ ภาคผนวก.pdf"]') as HTMLButtonElement).click();
    await confirmNext(true);

    expect(seen).toContain(
      'DELETE /api/CurriculumTransfers/7/files?filePath=uploads/transfers/%E0%B8%A0%E0%B8%B2%E0%B8%84%E0%B8%9C%E0%B8%99%E0%B8%A7%E0%B8%81.pdf',
    );
    expect(text(el)).toContain('เอกสารผลการเทียบ (1)');
  });
});
