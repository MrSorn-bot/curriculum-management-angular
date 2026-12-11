import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Params, Router } from '@angular/router';

import { NavigationHistory } from '../../core/navigation/navigation-history';
import { Icon } from './icon';

/**
 * The one "ย้อนกลับ" button of the app: goes back to the page the user came from, or to
 * `fallback` (the page's parent) when there is no in-app page behind it.
 * Rendered as a real link to the fallback so opening it in a new tab still works.
 */
@Component({
  selector: 'app-back-button',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <a class="btn btn-ghost mb-4" [attr.href]="href()" (click)="goBack($event)">
      <app-icon name="chevron-left" [size]="16" /> ย้อนกลับ
    </a>
  `,
})
export class BackButton {
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly history = inject(NavigationHistory);

  /** Router commands or a URL of the parent page. */
  readonly fallback = input.required<string | readonly (string | number)[]>();
  readonly fallbackQuery = input<Params>({});

  private readonly fallbackTree = computed(() => {
    const fallback = this.fallback();
    const commands = typeof fallback === 'string' ? [fallback] : [...fallback];
    return this.router.createUrlTree(commands, { queryParams: this.fallbackQuery() });
  });

  protected readonly href = computed(() =>
    this.location.prepareExternalUrl(this.router.serializeUrl(this.fallbackTree())),
  );

  protected goBack(event: MouseEvent): void {
    // Modified or middle clicks keep the normal link behaviour (new tab / window).
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
      return;
    }
    event.preventDefault();
    this.history.back(this.fallbackTree()).catch((error: unknown) => {
      // A failed navigation leaves the user on this page; record why rather than drop it.
      console.error('ย้อนกลับไม่สำเร็จ', error);
    });
  }
}
