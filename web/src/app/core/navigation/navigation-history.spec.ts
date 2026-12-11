import { Location } from '@angular/common';
import { SpyLocation, provideLocationMocks } from '@angular/common/testing';
import { ApplicationRef, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';

import { MAX_ENTRIES, NavigationHistory } from './navigation-history';

@Component({ template: '' })
class PageStub {}

describe('NavigationHistory', () => {
  let router: Router;
  let location: SpyLocation;
  let history: NavigationHistory;

  /** The router handles popstate in a timeout, then counts the navigation as a pending task. */
  const settle = async () => {
    await new Promise((resolve) => setTimeout(resolve));
    await TestBed.inject(ApplicationRef).whenStable();
  };

  const go = async (url: string, extras: Parameters<Router['navigateByUrl']>[1] = {}) => {
    await router.navigateByUrl(url, extras);
    await settle();
  };

  /** The browser's own back / forward / jump buttons. */
  const browser = {
    back: async () => {
      location.back();
      await settle();
    },
    forward: async () => {
      location.forward();
      await settle();
    },
    jump: async (pages: number) => {
      location.historyGo(pages);
      await settle();
    },
  };

  /** Presses "ย้อนกลับ" with `/parent` as the page's parent. */
  const pressBack = async () => {
    await history.back(router.parseUrl('/parent'));
    await settle();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'old-b', redirectTo: 'b' },
          { path: ':page', component: PageStub },
          { path: 'p/:n', component: PageStub },
        ]),
        provideLocationMocks(),
      ],
    });
    router = TestBed.inject(Router);
    location = TestBed.inject(Location) as SpyLocation;
    // Bootstrapping the app does this; without it the router ignores the browser's back button.
    router.setUpLocationChangeListener();
    // Created before the first navigation, as provideAppInitializer does in the app.
    history = TestBed.inject(NavigationHistory);
  });

  describe('with an in-app page behind', () => {
    it('goes back to the page the user came from', async () => {
      await go('/a');
      await go('/b');
      const browserBack = vi.spyOn(location, 'back');

      await pressBack();

      expect(browserBack).toHaveBeenCalledOnce();
      expect(router.url).toBe('/a');
    });

    it('walks back through several pages, then falls back to the parent', async () => {
      await go('/a');
      await go('/b');
      await go('/c');

      await pressBack();
      expect(router.url).toBe('/b');
      await pressBack();
      expect(router.url).toBe('/a');
      await pressBack();
      expect(router.url).toBe('/parent');
    });

    it('keeps the query string of the earlier page (filters come back)', async () => {
      await go('/list?search=ไทย%20✓&level=BACHELOR');
      await go('/detail');

      await pressBack();

      const back = router.parseUrl(router.url);
      expect(back.root.children['primary']?.toString()).toBe('list');
      expect(back.queryParams).toEqual({ search: 'ไทย ✓', level: 'BACHELOR' });
    });

    it('records the URL after redirects', async () => {
      await go('/a');
      await go('/old-b');
      await go('/c');

      await pressBack();

      expect(router.url).toBe('/b');
    });
  });

  describe('without an in-app page behind', () => {
    it('goes to the parent when the page was opened directly', async () => {
      await go('/a');
      const browserBack = vi.spyOn(location, 'back');

      await pressBack();

      expect(browserBack).not.toHaveBeenCalled();
      expect(router.url).toBe('/parent');
    });

    it('replaces the page with the parent instead of adding one', async () => {
      await go('/a');

      await pressBack();

      expect(location.urlChanges.at(-1)).toBe('replace: /parent');
      // The parent's own back goes further up, not back down to /a.
      const browserBack = vi.spyOn(location, 'back');
      await pressBack();
      expect(browserBack).not.toHaveBeenCalled();
    });

    it('ignores navigations that skip the location change', async () => {
      await go('/a');
      await go('/b', { skipLocationChange: true });

      await pressBack();

      expect(router.url).toBe('/parent');
    });
  });

  describe("the browser's back and forward buttons", () => {
    it('follows a browser back, so "ย้อนกลับ" continues from there', async () => {
      await go('/a');
      await go('/b');
      await go('/c');
      await browser.back();
      expect(router.url).toBe('/b');

      await pressBack();

      expect(router.url).toBe('/a');
    });

    it('follows a browser forward', async () => {
      await go('/a');
      await go('/b');
      await browser.back();
      await browser.forward();
      expect(router.url).toBe('/b');

      await pressBack();

      expect(router.url).toBe('/a');
    });

    it('falls back to the parent after a jump of several pages to the first one', async () => {
      await go('/a');
      await go('/b');
      await go('/c');
      await browser.jump(-2);
      expect(router.url).toBe('/a');
      const browserBack = vi.spyOn(location, 'back');

      await pressBack();

      // location.back() here would leave the app.
      expect(browserBack).not.toHaveBeenCalled();
      expect(router.url).toBe('/parent');
    });

    it('lands on the right page after jumping back and forward by several pages', async () => {
      await go('/a');
      await go('/b');
      await go('/c');
      await go('/d');
      await browser.jump(-3);
      await browser.jump(2);
      expect(router.url).toBe('/c');

      await pressBack();
      expect(router.url).toBe('/b');
      await pressBack();
      expect(router.url).toBe('/a');
    });

    it('starts over when the browser returns to a page it does not know (from before a refresh)', async () => {
      await go('/a');
      await go('/b');
      // A popstate with no router state, as for an entry written before the page was reloaded.
      location.simulateUrlPop('/a');
      await settle();
      expect(router.url).toBe('/a');

      await pressBack();

      expect(router.url).toBe('/parent');
    });
  });

  describe('replaced and new pages', () => {
    it('replaces the current page when the URL is replaced (filters typed on a list)', async () => {
      await go('/a');
      await go('/list?search=x');
      await go('/list?search=xy', { replaceUrl: true });
      await go('/detail');

      await pressBack();
      expect(router.url).toBe('/list?search=xy');
      await pressBack();
      expect(router.url).toBe('/a');
    });

    it('drops the pages ahead when a new page is opened after going back', async () => {
      await go('/a');
      await go('/b');
      await go('/c');
      await browser.back();
      await go('/d');

      await pressBack();
      expect(router.url).toBe('/b');
      await pressBack();
      expect(router.url).toBe('/a');
      await pressBack();
      expect(router.url).toBe('/parent');
    });

    it(`keeps only the last ${MAX_ENTRIES} pages`, async () => {
      const visited = MAX_ENTRIES + 5;
      for (let n = 1; n <= visited; n++) await go(`/p/${n}`);

      let steps = 0;
      while (router.url !== '/parent' && steps < visited) {
        await pressBack();
        steps++;
      }

      // Back to the oldest page kept, then one more step to the parent.
      expect(steps).toBe(MAX_ENTRIES);
      expect(steps).toBeLessThan(visited);
    });
  });
});
