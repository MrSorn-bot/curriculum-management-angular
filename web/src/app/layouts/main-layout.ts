import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';

import { AuthStore } from '../core/auth/auth.store';
import { roleLabel } from '../core/utils/labels';
import { sectionForUrl } from '../core/utils/sections';
import { Avatar } from '../shared/ui/avatar';
import { Icon } from '../shared/ui/icon';

interface NavItem {
  label: string;
  link: string;
  /** Extra URL prefixes that should also highlight this item. */
  matches?: string[];
  adminOnly?: boolean;
}

interface NavGroup {
  label: string;
  adminOnly?: boolean;
  items: NavItem[];
}

const NAV_GROUPS: NavGroup[] = [
  { label: 'ภาพรวม', items: [{ label: 'หน้าหลัก', link: '/dashboard' }] },
  {
    label: 'หลักสูตร',
    items: [
      {
        label: 'จัดการหลักสูตร',
        link: '/curriculums',
        matches: ['/majors', '/component-groups', '/component-courses', '/lecturers'],
      },
    ],
  },
  {
    label: 'รายวิชา',
    items: [
      { label: 'รายวิชา', link: '/courses' },
      { label: 'การขอรหัสวิชา', link: '/course-code-requests' },
      { label: 'ตรวจสอบข้อมูลซ้ำ/คล้าย', link: '/similarity-check' },
    ],
  },
  {
    label: 'การเทียบ',
    items: [
      { label: 'เอกสารเทียบหลักสูตร', link: '/curriculum-transfers' },
      { label: 'คลังหน่วยกิตระยะสั้น', link: '/short-course-transfers' },
    ],
  },
  {
    label: 'ข้อมูลตั้งต้น',
    items: [
      { label: 'วิชาเอก / สาขา', link: '/major-masters' },
      {
        label: 'หมวดวิชา',
        link: '/component-types',
        matches: ['/group-types'],
        adminOnly: true,
      },
    ],
  },
  {
    label: 'ผู้ดูแลระบบ',
    adminOnly: true,
    items: [{ label: 'ผู้ใช้งานและสิทธิ์', link: '/admin/users' }],
  },
];

@Component({
  selector: 'app-main-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, Avatar, Icon],
  templateUrl: './main-layout.html',
})
export class MainLayout {
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  protected readonly auth = inject(AuthStore);

  protected readonly sidebarOpen = signal(false);
  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');
  private readonly closeButton = viewChild.required<ElementRef<HTMLButtonElement>>('closeButton');
  private readonly mainContent = viewChild.required<ElementRef<HTMLElement>>('mainContent');
  private readonly url = signal(this.router.url);

  protected readonly section = computed(() => sectionForUrl(this.url()));
  protected readonly roleText = computed(() => this.auth.roles().map(roleLabel).join(', ') || '-');

  protected readonly groups = computed(() => {
    const isAdmin = this.auth.isAdmin();
    return NAV_GROUPS.filter((g) => !g.adminOnly || isAdmin)
      .map((g) => ({ ...g, items: g.items.filter((i) => !i.adminOnly || isAdmin) }))
      .filter((g) => g.items.length > 0);
  });

  /** Path of the nav item that owns the current URL (deep pages highlight their section). */
  protected readonly activeLink = computed(() => {
    const path = this.url().split(/[?#]/)[0];
    for (const group of NAV_GROUPS) {
      for (const item of group.items) {
        const prefixes = [item.link, ...(item.matches ?? [])];
        if (prefixes.some((p) => path === p || path.startsWith(`${p}/`))) return item.link;
      }
    }
    return '';
  });

  constructor() {
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((e) => {
        this.url.set(e.urlAfterRedirects);
        this.sidebarOpen.set(false);
      });
  }

  /* The drawer is invisible until the next render, so focus has to wait for it (WCAG 2.4.3). */
  protected openSidebar(): void {
    this.sidebarOpen.set(true);
    afterNextRender(() => this.closeButton().nativeElement.focus(), { injector: this.injector });
  }

  protected closeSidebar(): void {
    if (!this.sidebarOpen()) return;
    this.sidebarOpen.set(false);
    this.menuButton().nativeElement.focus();
  }

  protected skipToContent(): void {
    this.mainContent().nativeElement.focus();
  }

  protected async logout(): Promise<void> {
    this.auth.logout();
    await this.router.navigate(['/login']);
  }
}
