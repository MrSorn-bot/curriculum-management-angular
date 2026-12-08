import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { BrowseLecturers } from './browse-lecturers';

const CURRICULA = [
  { curriculumId: 1, curriculumCode: 'CS65', curriculumNameTh: 'วิทยาการคอมพิวเตอร์ 2565' },
  { curriculumId: 2, curriculumCode: 'IT67', curriculumNameTh: 'เทคโนโลยีสารสนเทศ 2567' },
];

const MAJORS: Record<number, { name: string; curriculumId: number }> = {
  11: { name: 'วิทยาการข้อมูล', curriculumId: 1 },
  12: { name: 'ปัญญาประดิษฐ์', curriculumId: 1 },
  21: { name: 'เครือข่าย', curriculumId: 2 },
};

function role(lecturerId: number, majorId: number, roleType: string, lecturerStatus = 'ACTIVE') {
  const major = MAJORS[majorId];
  const curriculum = CURRICULA.find((c) => c.curriculumId === major.curriculumId);
  return {
    lecturerMajorRoleId: lecturerId * 100 + majorId,
    lecturerId,
    prefixTh: 'ดร.',
    lecturerNameTh: `อาจารย์ ${lecturerId}`,
    lecturerNameEn: null,
    academicRank: 'อาจารย์',
    lecturerImagePath: null,
    lecturerStatus,
    majorId,
    majorNameTh: major.name,
    majorNameEn: null,
    curriculumId: major.curriculumId,
    curriculumCode: curriculum?.curriculumCode,
    curriculumNameTh: curriculum?.curriculumNameTh,
    roleType,
    startDate: '2024-01-01',
    remark: null,
    sortOrder: lecturerId,
  };
}

const ROLES = [
  role(1, 11, 'อาจารย์ผู้รับผิดชอบหลักสูตร'),
  role(2, 11, 'อาจารย์ผู้สอน'),
  role(2, 12, 'อาจารย์ผู้สอน'),
  role(3, 21, 'อาจารย์ประจำหลักสูตร'),
  role(4, 11, 'อาจารย์ผู้สอน', 'INACTIVE'),
];

function paged<T>(data: T[]) {
  return { pageIndex: 1, pageSize: 200, totalCount: data.length, totalPages: 1, data };
}

describe('BrowseLecturers major filter', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(
          [{ path: 'browse/lecturers', component: BrowseLecturers }],
          withComponentInputBinding(),
        ),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  /** Answers the curricula and lecturer-role requests until none are pending. */
  async function settle(): Promise<void> {
    for (let round = 0; round < 20; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (pending.length === 0) break;
      for (const req of pending) {
        if (req.request.url.endsWith('/Curriculums')) {
          req.flush(paged(CURRICULA));
        } else {
          const curriculumId = req.request.params.get('curriculumId');
          req.flush(
            paged(ROLES.filter((r) => !curriculumId || r.curriculumId === Number(curriculumId))),
          );
        }
      }
    }
    await harness.fixture.whenStable();
  }

  async function open(url: string): Promise<HTMLElement> {
    await harness.navigateByUrl(url);
    await settle();
    return harness.routeNativeElement as HTMLElement;
  }

  const majorHeadings = (el: HTMLElement) =>
    [...el.querySelectorAll('article h3')].map((h) => h.textContent?.trim());
  const countText = (el: HTMLElement) =>
    el.querySelector('[aria-live="polite"]')?.textContent?.trim();

  async function choose(select: HTMLSelectElement, value: string): Promise<void> {
    select.value = value;
    select.dispatchEvent(new Event('change'));
    await settle();
  }

  it('lists every major when no major is chosen', async () => {
    const el = await open('/browse/lecturers');

    expect(majorHeadings(el)).toEqual(['ปัญญาประดิษฐ์', 'วิทยาการข้อมูล', 'เครือข่าย']);
    expect(countText(el)).toBe('พบอาจารย์ 3 คน');
  });

  it('offers each major with its curriculum code, sorted by name', async () => {
    const el = await open('/browse/lecturers');
    const select = el.querySelector<HTMLSelectElement>('#bl-major');

    expect([...(select?.options ?? [])].map((o) => o.textContent?.trim())).toEqual([
      'ทุกวิชาเอก',
      'เครือข่าย · IT67',
      'ปัญญาประดิษฐ์ · CS65',
      'วิทยาการข้อมูล · CS65',
    ]);
  });

  it('shows only the major from ?majorId= and skips inactive lecturers', async () => {
    const el = await open('/browse/lecturers?curriculumId=1&majorId=11');

    expect(majorHeadings(el)).toEqual(['วิทยาการข้อมูล']);
    expect(countText(el)).toBe('พบอาจารย์ 2 คน');
    expect(el.textContent).not.toContain('อาจารย์ 4');
    expect(el.querySelector<HTMLSelectElement>('#bl-major')?.value).toBe('11');
  });

  it('puts the chosen major in the URL and keeps the curriculum', async () => {
    const el = await open('/browse/lecturers?curriculumId=1');

    await choose(el.querySelector('#bl-major') as HTMLSelectElement, '12');

    expect(router.url).toBe('/browse/lecturers?curriculumId=1&majorId=12');
    expect(majorHeadings(el)).toEqual(['ปัญญาประดิษฐ์']);
  });

  it('removes majorId from the URL when "ทุกวิชาเอก" is chosen', async () => {
    const el = await open('/browse/lecturers?majorId=11');

    await choose(el.querySelector('#bl-major') as HTMLSelectElement, '');

    expect(router.url).toBe('/browse/lecturers');
    expect(majorHeadings(el)).toHaveLength(3);
  });

  it('clears the major when the curriculum changes, since a major belongs to one curriculum', async () => {
    const el = await open('/browse/lecturers?curriculumId=1&majorId=11');

    await choose(el.querySelector('#bl-curriculum') as HTMLSelectElement, '2');

    expect(router.url).toBe('/browse/lecturers?curriculumId=2');
    expect(majorHeadings(el)).toEqual(['เครือข่าย']);
  });

  it('ignores a majorId that is not a number', async () => {
    const el = await open('/browse/lecturers?majorId=abc');

    expect(majorHeadings(el)).toHaveLength(3);
  });

  it('says nothing was found for a major with no lecturers', async () => {
    const el = await open('/browse/lecturers?majorId=999');

    expect(majorHeadings(el)).toEqual([]);
    expect(el.textContent).toContain('ไม่พบข้อมูลอาจารย์');
    expect(countText(el)).toBe('พบอาจารย์ 0 คน');
  });
});
