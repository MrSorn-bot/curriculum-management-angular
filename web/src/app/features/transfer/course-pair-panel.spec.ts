import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import type { CurriculumTransfer } from '../../core/models';
import { ConfirmService } from '../../core/ui/confirm.service';
import { CoursePairPanel } from './course-pair-panel';

const BASE = '/api/CurriculumTransfers/7';

const TRANSFER = {
  curriculumTransferId: 7,
  oldCurriculumId: 1,
  oldCurriculumCode: 'CS60',
  newCurriculumId: 2,
  newCurriculumCode: 'CS65',
} as CurriculumTransfer;

const course = (courseId: number, courseCode: string | null, courseNameTh: string) => ({
  courseId,
  courseCode,
  courseNameTh,
  courseNameEn: null,
  credit: 3,
});

const OPTIONS = {
  oldCourses: [
    course(1, '01001', 'คณิตศาสตร์'),
    course(2, 'CS 101', 'การเขียนโปรแกรม'),
    course(3, null, 'ฟิสิกส์ทั่วไป'),
    course(4, '04004', 'วิชาที่ไม่มีคู่'),
  ],
  newCourses: [
    course(1, '01001', 'คณิตศาสตร์'),
    course(20, 'cs101', 'การเขียนโปรแกรมเบื้องต้น'),
    course(30, '03030', 'ฟิสิกส์ ทั่วไป'),
  ],
};

const pair = (id: number, oldCourseId: number, newCourseId: number) => ({
  curriculumTransferCourseId: id,
  oldCourseId,
  oldCourseCode: `O${oldCourseId}`,
  oldCourseNameTh: `เก่า ${oldCourseId}`,
  oldCourseCredit: 3,
  newCourseId,
  newCourseCode: `N${newCourseId}`,
  newCourseNameTh: `ใหม่ ${newCourseId}`,
  newCourseCredit: 3,
  note: null,
});

describe('CoursePairPanel', () => {
  let fixture: ComponentFixture<CoursePairPanel>;
  let http: HttpTestingController;
  let el: HTMLElement;
  let emitted: number[];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    emitted = [];
  });

  afterEach(() => http.verify());

  const tick = () => new Promise((resolve) => setTimeout(resolve));

  /** Waits for the next request matching url (and method), so tests can answer it. */
  async function next(url: string, method = 'GET'): Promise<TestRequest> {
    for (let i = 0; i < 20; i++) {
      const found = http.match((r) => r.urlWithParams === url && r.method === method);
      if (found.length) return found[0];
      await tick();
    }
    throw new Error(`No ${method} ${url}`);
  }

  async function render(options: { canManage: boolean; pairs?: unknown[]; autoPair?: boolean }) {
    fixture = TestBed.createComponent(CoursePairPanel);
    fixture.componentRef.setInput('transfer', TRANSFER);
    fixture.componentRef.setInput('canManage', options.canManage);
    fixture.componentRef.setInput('autoPair', options.autoPair ?? false);
    fixture.componentInstance.changed.subscribe((count) => emitted.push(count));
    fixture.detectChanges();
    (await next(`${BASE}/courses`)).flush(options.pairs ?? []);
    if (options.canManage) (await next(`${BASE}/course-options`)).flush(OPTIONS);
    await settle();
    el = fixture.nativeElement as HTMLElement;
  }

  async function settle() {
    await tick();
    await fixture.whenStable();
  }

  /** Visible text with one space between elements (Angular strips whitespace between tags). */
  const text = (node: Element | null | undefined) => {
    if (!node) return undefined;
    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) {
      const part = walker.currentNode.textContent?.replace(/\s+/g, ' ').trim();
      if (part) parts.push(part);
    }
    return parts.join(' ');
  };
  const pairRows = () =>
    [...el.querySelectorAll('table[aria-label="คู่รายวิชาที่จับคู่แล้ว"] tbody tr')].map(text);
  const button = (label: string) =>
    [...el.querySelectorAll('button')].find((b) => text(b)?.startsWith(label)) as HTMLButtonElement;
  const courseButton = (side: 'เก่า' | 'ใหม่', name: string) =>
    [...el.querySelectorAll(`section[aria-label="รายวิชาหลักสูตร${side}"] li button`)].find((b) =>
      text(b)?.includes(name),
    ) as HTMLButtonElement;

  it('shows saved pairs read-only and does not load course options without manage rights', async () => {
    await render({ canManage: false, pairs: [pair(1, 1, 1)] });

    expect(pairRows()).toEqual(['1 O1 เก่า 1 (3 นก.) N1 ใหม่ 1 (3 นก.) -']);
    expect(el.querySelector('#cp-search-old')).toBeNull();
    expect(button('จับคู่')).toBeUndefined();
  });

  it('says there are no pairs yet', async () => {
    await render({ canManage: false });

    expect(pairRows()).toEqual(['ยังไม่มีการจับคู่รายวิชา']);
  });

  it('suggests same course, same code (ignoring spaces and case) and same name', async () => {
    await render({ canManage: true });

    expect(text(button('พบ'))).toBe('พบ 3 คู่ – ตรวจสอบ');
    button('พบ').click();
    await settle();

    const rows = [...el.querySelectorAll('table[aria-label="คู่รายวิชาที่ระบบแนะนำ"] tbody tr')];
    expect(rows.map((r) => text(r.querySelector('td:last-child')))).toEqual([
      'วิชาเดียวกัน',
      'รหัสวิชาตรงกัน',
      'ชื่อวิชาตรงกัน',
    ]);
  });

  it('skips old courses that are already paired when suggesting', async () => {
    await render({ canManage: true, pairs: [pair(1, 1, 1)] });

    expect(text(button('พบ'))).toBe('พบ 2 คู่ – ตรวจสอบ');
  });

  it('pairs the picked courses with a note and reports the new count', async () => {
    await render({ canManage: true });

    courseButton('เก่า', 'วิชาที่ไม่มีคู่').click();
    courseButton('ใหม่', 'ฟิสิกส์').click();
    const note = el.querySelector('#cp-note') as HTMLInputElement;
    note.value = '  เทียบได้บางส่วน  ';
    note.dispatchEvent(new Event('input'));
    await settle();
    button('จับคู่').click();

    const req = await next(`${BASE}/courses`, 'POST');
    expect(req.request.body).toEqual({ oldCourseId: 4, newCourseId: 30, note: 'เทียบได้บางส่วน' });
    req.flush([pair(9, 4, 30)]);
    await settle();

    expect(pairRows()).toHaveLength(1);
    expect(emitted).toEqual([1]);
  });

  it('blocks pairing the same two courses twice', async () => {
    await render({ canManage: true, pairs: [pair(1, 1, 1)] });

    courseButton('เก่า', 'คณิตศาสตร์').click();
    courseButton('ใหม่', 'คณิตศาสตร์').click();
    await settle();

    expect(text(el)).toContain('คู่รายวิชานี้จับคู่ไว้แล้ว');
    expect(button('จับคู่').disabled).toBe(true);
  });

  it('filters each list by code or name', async () => {
    await render({ canManage: true });

    const search = el.querySelector('#cp-search-old') as HTMLInputElement;
    search.value = 'ฟิสิกส์';
    search.dispatchEvent(new Event('input'));
    await settle();

    const names = [...el.querySelectorAll('section[aria-label="รายวิชาหลักสูตรเก่า"] li button')].map(
      text,
    );
    expect(names).toEqual(['- ฟิสิกส์ทั่วไป 3 นก.']);
  });

  it('removes a pair only after confirming', async () => {
    await render({ canManage: true, pairs: [pair(1, 1, 1), pair(2, 2, 20)] });
    const confirm = TestBed.inject(ConfirmService);

    (el.querySelector('button[aria-label^="ลบคู่รายวิชา เก่า 1"]') as HTMLButtonElement).click();
    await settle();
    const request = confirm.current();
    expect(request?.message).toContain('เก่า 1');
    confirm.settle(request?.id ?? 0, true);

    (await next(`${BASE}/courses/1`, 'DELETE')).flush(null);
    await settle();
    expect(pairRows()).toHaveLength(1);
    expect(emitted).toEqual([1]);
  });

  it('keeps the pair when the confirmation is cancelled', async () => {
    await render({ canManage: true, pairs: [pair(1, 1, 1)] });
    const confirm = TestBed.inject(ConfirmService);

    (el.querySelector('button[aria-label^="ลบคู่รายวิชา"]') as HTMLButtonElement).click();
    await settle();
    confirm.settle(confirm.current()?.id ?? 0, false);
    await settle();

    expect(http.match(() => true)).toEqual([]);
    expect(pairRows()).toHaveLength(1);
  });

  it('pairs every suggestion on open when autoPair is set', async () => {
    await render({ canManage: true, autoPair: true });

    const req = await next(`${BASE}/courses/bulk`, 'POST');
    expect(req.request.body).toEqual([
      { oldCourseId: 1, newCourseId: 1, note: 'จับคู่อัตโนมัติ: วิชาเดียวกัน' },
      { oldCourseId: 2, newCourseId: 20, note: 'จับคู่อัตโนมัติ: รหัสวิชาตรงกัน' },
      { oldCourseId: 3, newCourseId: 30, note: 'จับคู่อัตโนมัติ: ชื่อวิชาตรงกัน' },
    ]);
    req.flush([pair(1, 1, 1), pair(2, 2, 20), pair(3, 3, 30)]);
    await settle();

    expect(text(el)).toContain('จับคู่อัตโนมัติแล้ว 3 คู่');
    expect(emitted).toEqual([3]);
  });

  it('shows an error when the pairs cannot be loaded', async () => {
    fixture = TestBed.createComponent(CoursePairPanel);
    fixture.componentRef.setInput('transfer', TRANSFER);
    fixture.detectChanges();
    (await next(`${BASE}/courses`)).flush(
      { message: 'ไม่พบข้อมูล' },
      { status: 404, statusText: 'Not Found' },
    );
    await settle();

    expect(text((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]'))).toBe(
      'ไม่พบข้อมูล',
    );
  });
});
