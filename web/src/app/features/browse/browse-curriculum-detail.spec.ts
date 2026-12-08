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
