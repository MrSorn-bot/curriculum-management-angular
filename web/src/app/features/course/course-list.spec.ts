import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { memoryStorage } from '../../../testing/memory-storage';

import { CourseList } from './course-list';

const page = (data: object[]) => ({
  pageIndex: 1,
  pageSize: 500,
  totalCount: data.length,
  totalPages: 1,
  data,
});

const MASTER = {
  majorMasterId: 2,
  nameTh: 'วิทยาการคอมพิวเตอร์',
  nameEn: 'Computer Science',
  description: null,
  status: 'ACTIVE',
};

const CATEGORY = {
  courseCategoryId: 6,
  majorMasterId: 2,
  majorMasterCode: null,
  majorMasterNameTh: 'วิทยาการคอมพิวเตอร์',
  nameTh: 'รายวิชาวิทยาการคอมพิวเตอร์',
  nameEn: null,
  description: null,
  sortOrder: 1,
  status: 'ACTIVE',
};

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
  descriptionTh: null,
  descriptionEn: null,
  status: 'ACTIVE',
  courseType: 0,
};

describe('CourseList course links', () => {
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

  async function render(): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(CourseList);
    fixture.componentRef.setInput('majorMasterId', '2');
    fixture.componentRef.setInput('courseCategoryId', '6');
    fixture.detectChanges();
    for (let round = 0; round < 10; round++) {
      await new Promise((resolve) => setTimeout(resolve));
      const pending = http.match(() => true);
      if (!pending.length) break;
      for (const req of pending) {
        const { url, urlWithParams } = req.request;
        if (url === '/api/MajorMasters') req.flush(page([MASTER]));
        else if (url === '/api/CourseCategories') req.flush(page([CATEGORY]));
        else if (url === '/api/Courses') req.flush(page([COURSE]));
        else throw new Error(`Unexpected ${urlWithParams}`);
      }
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('opens the full course page, keeping the major and category for the way back', async () => {
    const el = await render();

    const detailHref = '/courses/34?majorMasterId=2&courseCategoryId=6';
    const name = [...el.querySelectorAll('tbody a')].find(
      (a) => a.textContent?.trim() === 'การออกแบบและพัฒนาฐานข้อมูล',
    );
    expect(name?.getAttribute('href')).toBe(detailHref);
    // "ดู" repeats the name link for mouse users, so keyboard and screen readers skip it.
    const view = [...el.querySelectorAll('tbody a')].find((a) => a.textContent?.trim() === 'ดู');
    expect(view?.getAttribute('href')).toBe(detailHref);
    expect(view?.getAttribute('tabindex')).toBe('-1');
    expect(view?.getAttribute('aria-hidden')).toBe('true');
  });
});
