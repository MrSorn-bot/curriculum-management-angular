import { Location } from '@angular/common';
import { Injectable, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router, UrlTree } from '@angular/router';

/** Enough for any real way back; keeps the list from growing for the life of the tab. */
export const MAX_ENTRIES = 50;

/** One page of the browser's history, by the id of the navigation that last wrote it. */
interface HistoryEntry {
  id: number;
  url: string;
}

/**
 * Remembers the pages visited inside the app, so "ย้อนกลับ" returns to where the user really
 * came from. Without an in-app page behind it (direct link, new tab, refresh), going back
 * would leave the app, so it goes to the page's parent instead.
 *
 * Mirrors the browser's history list with a pointer: the router stamps every history entry
 * with its navigation id, and the browser's back/forward (including a jump of several pages)
 * hands that id back, so the pointer lands on the right entry.
 */
@Injectable({ providedIn: 'root' })
export class NavigationHistory {
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly entries: HistoryEntry[] = [];
  private current = -1;
  /** The navigation in progress and, for back/forward, the id of the entry it returns to. */
  private started: { id: number; restoredId: number | null } | null = null;

  constructor() {
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationStart) {
        this.started = { id: event.id, restoredId: event.restoredState?.navigationId ?? null };
      } else if (event instanceof NavigationEnd) {
        this.record(event);
      }
    });
  }

  /** Goes back one page inside the app, or to `fallback` when there is none. */
  async back(fallback: UrlTree): Promise<void> {
    if (this.current > 0) {
      this.location.back();
      return;
    }
    // Replaces the page so the parent's own "ย้อนกลับ" goes further up, not back down here.
    await this.router.navigateByUrl(fallback, { replaceUrl: true });
  }

  private record({ id, urlAfterRedirects: url }: NavigationEnd): void {
    const navigation = this.router.lastSuccessfulNavigation();
    if (navigation?.extras.skipLocationChange) return;
    const restoredId = this.started?.id === id ? this.started.restoredId : null;

    if (navigation?.trigger === 'popstate') {
      // Ids restart after a refresh, so the URL must match too.
      const index = this.entries.findIndex((entry) => entry.id === restoredId && entry.url === url);
      if (index === -1) {
        // An entry from before a refresh: what lies behind it is unknown, so start over here.
        this.entries.splice(0, this.entries.length, { id, url });
        this.current = 0;
      } else {
        // The router re-stamps the entry it returned to with this navigation's id.
        this.entries[index] = { id, url };
        this.current = index;
      }
      return;
    }

    if (navigation?.extras.replaceUrl && this.current >= 0) {
      this.entries[this.current] = { id, url };
      return;
    }

    // A new page drops the pages that were ahead of this one, as the browser does.
    this.entries.splice(this.current + 1, this.entries.length, { id, url });
    if (this.entries.length > MAX_ENTRIES) this.entries.shift();
    this.current = this.entries.length - 1;
  }
}
