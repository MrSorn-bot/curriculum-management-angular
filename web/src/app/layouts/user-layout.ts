import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';

import { AuthStore } from '../core/auth/auth.store';
import { sectionForUrl } from '../core/utils/sections';
import { Avatar } from '../shared/ui/avatar';
import { Icon } from '../shared/ui/icon';

const NAV_ITEMS = [
  { link: '/browse', label: 'หน้าหลัก', exact: true },
  { link: '/browse/curriculums', label: 'หลักสูตร', exact: false },
  { link: '/browse/courses', label: 'รายวิชา', exact: false },
  { link: '/browse/short-courses', label: 'หลักสูตรระยะสั้น', exact: false },
  { link: '/browse/course-comparisons', label: 'เอกสารเทียบหลักสูตร', exact: false },
  { link: '/browse/lecturers', label: 'อาจารย์', exact: false },
] as const;

@Component({
  selector: 'app-user-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Avatar, Icon],
  templateUrl: './user-layout.html',
})
export class UserLayout {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);
  protected readonly navItems = NAV_ITEMS;
  protected readonly menuOpen = signal(false);
  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');
  private readonly mainContent = viewChild.required<ElementRef<HTMLElement>>('mainContent');
  private readonly url = signal(this.router.url);
  protected readonly section = computed(() => sectionForUrl(this.url()));

  constructor() {
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((e) => {
        this.url.set(e.urlAfterRedirects);
        this.menuOpen.set(false);
      });
  }

  protected closeMenu(): void {
    if (!this.menuOpen()) return;
    this.menuOpen.set(false);
    this.menuButton().nativeElement.focus();
  }

  protected skipToContent(): void {
    this.mainContent().nativeElement.focus();
  }

  protected async logout(): Promise<void> {
    this.auth.logout();
    await this.router.navigate(['/browse']);
    // The pressed button is gone, so move focus to the page instead of losing it.
    this.skipToContent();
  }
}
