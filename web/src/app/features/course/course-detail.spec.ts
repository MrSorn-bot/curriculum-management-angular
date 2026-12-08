import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { AuthStore } from '../../core/auth/auth.store';
import { clearStoredAuth } from '../../core/auth/auth-storage';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { memoryStorage } from '../../../testing/memory-storage';

import { CourseDetail } from './course-detail';

const COURSE = {
  courseId: 34,
  courseCategoryId: 6,
  courseCategoryNameTh: 'รายวิชาวิทยาการคอมพิวเตอร์',
  majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
  courseCode: '41223037',
  courseNameTh: 'การออกแบบและพัฒนาฐานข้อมูล',
  courseNameEn: 'Database Design and Development',
  courseYear: 2569,
  credit: 3,
  lectureHours: 2,
  practiceHours: 2,
  selfStudyHours: 5,
  descriptionTh: 'แบบจำลองข้อมูลเชิงสัมพันธ์',
  descriptionEn: null,
  status: 'ACTIVE',
  courseType: 0,
};

const usage = (curriculumId: number, majorNameTh: string) => ({
  courseId: 34,
  courseCode: '41223037',
  courseNameTh: 'การออกแบบและพัฒนาฐานข้อมูล',
  courseYear: 2569,
  majorId: curriculumId * 10,
  majorNameTh,
  curriculumId,
  curriculumCode: 'BSC-2569',
  curriculumNameTh: 'หลักสูตรวิทยาศาสตรบัณฑิต',
  curriculumYear: 2569,
});

const USAGES = [
  usage(3, 'วิชาเอกวิทยาการคอมพิวเตอร์'),
  usage(3, 'วิชาเอกการจัดการข้อมูลและปัญญาประดิษฐ์ประยุกต์'),
];

const REQUESTS = [
  {
    courseCodeRequestId: 9,
    courseId: 34,
    courseCode: '41223037',
    courseNameTh: 'การออกแบบและพัฒนาฐานข้อมูล',
    courseYear: 2569,
    requesterUnit: 'คณะวิทยาการจัดการ',
    requestDate: '2026-10-20T00:00:00',
    sourceDetail: 'บันทึกข้อความ ที่ 123/2569',
    status: 'ACTIVE',
    remark: 'ใช้ในกลุ่มวิชาเลือก',
  },
];

const page = (data: object[]) => ({
  pageIndex: 1,
  pageSize: 100,
  totalCount: data.length,
  totalPages: 1,
  data,
});

describe('CourseDetail', () => {
  let http: HttpTestingController;
  /** Every request answered so far, as "METHOD url?params". */
  let seen: string[];
  let bodies: unknown[];
  let course: object | null;
  let usages: object[];
  let requests: object[];
  let usagesFail: boolean;
  let majorsFail: boolean;

  beforeEach(() => {
    vi.stubGlobal('localStorage', memoryStorage());
    vi.stubGlobal('sessionStorage', memoryStorage());
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    seen = [];
    bodies = [];
    course = COURSE;
    usages = USAGES;
    requests = REQUESTS;
    usagesFail = false;
    majorsFail = false;
    // jsdom has no <dialog> methods; the modal only needs the open flag to follow them.
    // Left in place after each test: TestBed closes open dialogs during its own teardown.
    Object.defineProperty(HTMLDialogElement.prototype, 'showModal', {
      configurable: true,
      value(this: HTMLDialogElement) {
        this.open = true;
      },
    });
    Object.defineProperty(HTMLDialogElement.prototype, 'close', {
      configurable: true,
      value(this: HTMLDialogElement) {
        this.open = false;
      },
    });
  });

  afterEach(() => {
    http.verify();
    clearStoredAuth();
    vi.unstubAllGlobals();
  });

  const tick = (ms = 0) => new Promise((resolve) => setTimeout(resolve, ms));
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
        const { method, url, urlWithParams, body } = req.request;
        seen.push(`${method} ${urlWithParams}`);
        if (method !== 'GET') bodies.push(body);
        if (url === '/api/Courses/34') {
          if (course) req.flush(course);
          else req.flush({ message: 'ไม่พบข้อมูล' }, { status: 404, statusText: 'Not Found' });
        } else if (url === '/api/CourseCodeRequests/curriculum-usages') {
          if (usagesFail) req.flush(null, { status: 500, statusText: 'Server Error' });
          else req.flush(usages);
        } else if (url === '/api/CourseCodeRequests' && method === 'GET') req.flush(page(requests));
        else if (url === '/api/Majors') {
          if (majorsFail) req.flush(null, { status: 500, statusText: 'Server Error' });
          else req.flush(page([{ majorId: 6, majorNameTh: 'วิชาเอกวิทยาการคอมพิวเตอร์' }]));
        } else if (method === 'POST' || method === 'DELETE') req.flush(null);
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

  async function render(inputs: Record<string, unknown> = {}) {
    const fixture = TestBed.createComponent(CourseDetail);
    fixture.componentRef.setInput('courseId', '34');
    for (const [key, value] of Object.entries(inputs)) fixture.componentRef.setInput(key, value);
    fixture.detectChanges();
    await answer();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const section = (id: string) => el.querySelector(`section[aria-labelledby="${id}"]`);
    const settle = async () => {
      await answer();
      await fixture.whenStable();
    };
    return { fixture, el, section, settle };
  }

  it('shows the course, the curricula that use it and the other units', async () => {
    const { el, section } = await render();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('h1'))).toBe('การออกแบบและพัฒนาฐานข้อมูล');
    expect(text(el.querySelector('header'))).toContain('41223037');
    expect(text(el.querySelector('header'))).toContain('Database Design and Development');

    const info = text(section('ccrd-info'));
    expect(info).toContain('ปีรายวิชา / ชนิด 2569 · ปกติ');
    expect(info).toContain('หน่วยกิต 3 หน่วยกิต');
    expect(info).toContain('วิทยาการคอมพิวเตอร์ · รายวิชาวิทยาการคอมพิวเตอร์');
    expect(text(section('ccrd-hours'))).toBe('ชั่วโมงการเรียนรู้ 2 ทฤษฎี 2 ปฏิบัติ 5 ศึกษาด้วยตนเอง');
    const desc = text(section('ccrd-desc'));
    expect(desc).toContain('ภาษาไทย แบบจำลองข้อมูลเชิงสัมพันธ์');
    expect(desc).toContain('ภาษาอังกฤษ -');

    const curriculums = section('ccrd-curriculums');
    expect(curriculums?.querySelectorAll('li')).toHaveLength(1);
    expect(text(curriculums)).toContain('BSC-2569 · หลักสูตรวิทยาศาสตรบัณฑิต ปีหลักสูตร 2569');
    expect(text(curriculums)).toContain(
      'วิชาเอกวิทยาการคอมพิวเตอร์ วิชาเอกการจัดการข้อมูลและปัญญาประดิษฐ์ประยุกต์',
    );
    expect(curriculums?.querySelector('a')?.getAttribute('href')).toBe('/curriculums/3/majors');

    const units = text(section('ccrd-requests'));
    expect(units).toContain('คณะวิทยาการจัดการ');
    expect(units).toContain('บันทึกข้อความ ที่ 123/2569');
    expect(units).toContain('หมายเหตุ: ใช้ในกลุ่มวิชาเลือก');

    expect(seen).toContain('GET /api/CourseCodeRequests/curriculum-usages?courseId=34');
    expect(
      seen.some((r) => r.startsWith('GET /api/CourseCodeRequests?') && r.includes('courseId=34')),
    ).toBe(true);
  });

  it('says so when no curriculum or unit uses the course yet', async () => {
    usages = [];
    requests = [];
    const { section } = await render();

    expect(text(section('ccrd-curriculums'))).toContain('ยังไม่มีหลักสูตรที่ใช้รายวิชานี้');
    expect(text(section('ccrd-requests'))).toContain('ยังไม่มีหน่วยงานอื่นที่นำไปใช้');
  });

  it('shows an error and no sections when the course does not exist', async () => {
    course = null;
    const { el, section } = await render();

    expect(text(el.querySelector('[role="alert"]'))).toBe('ไม่สามารถโหลดข้อมูลรายวิชาได้');
    expect(el.querySelector('h1')).toBeNull();
    expect(section('ccrd-requests')).toBeNull();
    // A fixed link, so it still works when the page is opened directly.
    const back = el.querySelector('a.btn');
    expect(text(back)).toBe('← กลับไปหน้าการขอรหัสวิชา');
    expect(back?.getAttribute('href')).toBe('/course-code-requests');
  });

  it('keeps the rest of the page when only the curriculum usages fail', async () => {
    usagesFail = true;
    const { el, section } = await render();

    expect(text(el.querySelector('h1'))).toBe('การออกแบบและพัฒนาฐานข้อมูล');
    expect(text(section('ccrd-curriculums'))).toContain('โหลดข้อมูลหลักสูตรไม่สำเร็จ');
    expect(text(section('ccrd-requests'))).toContain('คณะวิทยาการจัดการ');
  });

  it('still shows the page to staff when the major suggestions fail to load', async () => {
    await signIn('Staff');
    majorsFail = true;
    const { el, section } = await render();

    expect(seen.some((r) => r.startsWith('GET /api/Majors?'))).toBe(true);
    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text(el.querySelector('h1'))).toBe('การออกแบบและพัฒนาฐานข้อมูล');
    expect(text(section('ccrd-requests'))).toContain('คณะวิทยาการจัดการ');
  });

  it('goes back to the course list with its major and category when opened from there', async () => {
    const { el } = await render({ origin: 'courses', majorMasterId: '2', courseCategoryId: '6' });

    const back = el.querySelector('a.btn');
    expect(text(back)).toBe('← กลับไปหน้ารายวิชา');
    expect(back?.getAttribute('href')).toBe('/courses?majorMasterId=2&courseCategoryId=6');
  });

  it('goes back to the plain course list when the list query is missing or not a number', async () => {
    const { el } = await render({ origin: 'courses', majorMasterId: 'abc' });

    expect(el.querySelector('a.btn')?.getAttribute('href')).toBe('/courses');
  });

  it('goes back to the course code requests when opened from there', async () => {
    const { el } = await render({ origin: 'course-code-requests', majorMasterId: '2' });

    const back = el.querySelector('a.btn');
    expect(text(back)).toBe('← กลับไปหน้าการขอรหัสวิชา');
    expect(back?.getAttribute('href')).toBe('/course-code-requests');
  });

  it('gives staff an edit link that keeps the course list selection', async () => {
    await signIn('Staff');
    const { el } = await render({ origin: 'courses', majorMasterId: '2', courseCategoryId: '6' });

    const edit = [...el.querySelectorAll('header a')].find((a) => text(a) === 'แก้ไขรายวิชา');
    expect(edit?.getAttribute('href')).toBe('/courses/34/edit?majorMasterId=2&courseCategoryId=6');
  });

  it('shows one hour count for an internship and still lists who uses it', async () => {
    course = { ...COURSE, courseType: 2, lectureHours: 0, practiceHours: 270, selfStudyHours: 0 };
    const { section } = await render();

    expect(text(section('ccrd-info'))).toContain('จำนวนชั่วโมงฝึกงาน 270 ชั่วโมง');
    expect(section('ccrd-hours')).toBeNull();
    expect(text(section('ccrd-requests'))).toContain('คณะวิทยาการจัดการ');
  });

  it('shows no credits and no usage cards for a short course, and loads no usage data', async () => {
    await signIn('Staff');
    course = { ...COURSE, courseType: 1 };
    const { el, section } = await render();

    expect(text(el.querySelector('h1'))).toBe('การออกแบบและพัฒนาฐานข้อมูล');
    expect(text(section('ccrd-info'))).not.toContain('หน่วยกิต');
    expect(el.querySelector('app-course-usage-panels')).toBeNull();
    expect(el.querySelector('app-course-code-request-dialog')).toBeNull();
    expect(seen).toEqual(['GET /api/Courses/34']);
  });

  it('hides the add, edit and delete buttons from a visitor', async () => {
    const { el } = await render();

    expect([...el.querySelectorAll('a')].map((a) => text(a))).not.toContain('แก้ไขรายวิชา');
    expect([...el.querySelectorAll('button')].map((b) => text(b))).not.toContain('บันทึกการนำไปใช้');
    expect(el.querySelector('button[aria-label^="แก้ไข "]')).toBeNull();
    expect(el.querySelector('button[aria-label^="ลบ "]')).toBeNull();
    // The majors only feed the staff dialog, so a visitor does not load them.
    expect(seen.some((r) => r.includes('/api/Majors'))).toBe(false);
  });

  it('lets staff add a unit with the course already chosen', async () => {
    await signIn('Staff');
    const { fixture, el, settle } = await render();

    const add = [...el.querySelectorAll('button')].find((b) => text(b) === 'บันทึกการนำไปใช้');
    add?.click();
    fixture.detectChanges();
    await fixture.whenStable();

    const courseInput = el.querySelector('#ccrd-course') as HTMLInputElement;
    expect(courseInput.value).toBe('41223037 - การออกแบบและพัฒนาฐานข้อมูล');
    expect(courseInput.readOnly).toBe(true);

    const unit = el.querySelector('#ccrd-unit') as HTMLInputElement;
    unit.value = 'คณะครุศาสตร์';
    unit.dispatchEvent(new Event('input'));
    el.querySelector('#ccr-form')?.dispatchEvent(new Event('submit'));
    await settle();

    expect(seen).toContain('POST /api/CourseCodeRequests');
    expect(bodies[0]).toMatchObject({ courseId: 34, requesterUnit: 'คณะครุศาสตร์' });
    // The list is fetched again after saving.
    expect(seen.filter((r) => r.startsWith('GET /api/CourseCodeRequests?'))).toHaveLength(2);
  });

  it('refuses a unit that already uses the course through the curriculum', async () => {
    await signIn('Staff');
    const { fixture, el, settle } = await render();

    [...el.querySelectorAll('button')].find((b) => text(b) === 'บันทึกการนำไปใช้')?.click();
    fixture.detectChanges();
    await fixture.whenStable();
    const unit = el.querySelector('#ccrd-unit') as HTMLInputElement;
    unit.value = 'วิชาเอกวิทยาการคอมพิวเตอร์';
    unit.dispatchEvent(new Event('input'));
    el.querySelector('#ccr-form')?.dispatchEvent(new Event('submit'));
    await settle();

    expect(seen.some((r) => r.startsWith('POST'))).toBe(false);
    expect(
      TestBed.inject(ToastService)
        .messages()
        .map((m) => m.message),
    ).toContain('สาขานี้ใช้รายวิชานี้ในหลักสูตรอยู่แล้ว (ระบบเพิ่มให้อัตโนมัติจากโครงสร้างหลักสูตร)');
  });

  it('lets staff delete a unit after confirming', async () => {
    await signIn('Admin');
    const { el, settle } = await render();

    (el.querySelector('button[aria-label="ลบ คณะวิทยาการจัดการ"]') as HTMLButtonElement).click();
    const confirm = TestBed.inject(ConfirmService);
    for (let i = 0; i < 20 && !confirm.current(); i++) await tick();
    confirm.settle(confirm.current()?.id ?? 0, true);
    await settle();

    expect(seen).toContain('DELETE /api/CourseCodeRequests/9');
    expect(seen.filter((r) => r.startsWith('GET /api/CourseCodeRequests?'))).toHaveLength(2);
  });

  it('keeps the list on screen while it reloads after a delete', async () => {
    await signIn('Staff');
    const { fixture, el, section, settle } = await render();

    (el.querySelector('button[aria-label="ลบ คณะวิทยาการจัดการ"]') as HTMLButtonElement).click();
    const confirm = TestBed.inject(ConfirmService);
    for (let i = 0; i < 20 && !confirm.current(); i++) await tick();
    confirm.settle(confirm.current()?.id ?? 0, true);
    await tick();
    http.expectOne((r) => r.method === 'DELETE').flush(null);
    await tick();
    TestBed.tick();
    fixture.detectChanges();
    // Held back so the page is checked mid-reload; answered at the end.
    const pendingReload = http.match((r) => r.url === '/api/CourseCodeRequests');

    expect(pendingReload).toHaveLength(1);
    expect(text(section('ccrd-requests'))).toContain('คณะวิทยาการจัดการ');
    expect(text(section('ccrd-requests'))).not.toContain('กำลังโหลดข้อมูล');

    for (const req of pendingReload) req.flush(page(requests));
    await settle();
  });

  it('keeps the unit when staff cancel the delete', async () => {
    await signIn('Staff');
    const { el, settle } = await render();

    (el.querySelector('button[aria-label="ลบ คณะวิทยาการจัดการ"]') as HTMLButtonElement).click();
    const confirm = TestBed.inject(ConfirmService);
    for (let i = 0; i < 20 && !confirm.current(); i++) await tick();
    confirm.settle(confirm.current()?.id ?? 0, false);
    await settle();

    expect(seen.some((r) => r.startsWith('DELETE'))).toBe(false);
  });
});
