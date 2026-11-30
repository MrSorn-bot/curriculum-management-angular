import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (totalPages() > 0) {
      <nav
        class="mt-4 flex flex-col gap-3 text-sm text-slate-600 sm:flex-row sm:items-center sm:justify-between"
        aria-label="แบ่งหน้า"
      >
        <span role="status">ทั้งหมด {{ totalCount().toLocaleString() }} รายการ</span>
        <div class="flex items-center justify-between gap-3">
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [attr.aria-disabled]="!canGoBack()"
            (click)="go(pageIndex() - 1, canGoBack())"
          >
            ก่อนหน้า
          </button>
          <span role="status">หน้า {{ pageIndex() }} / {{ totalPages() }}</span>
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [attr.aria-disabled]="!canGoForward()"
            (click)="go(pageIndex() + 1, canGoForward())"
          >
            ถัดไป
          </button>
        </div>
      </nav>
    }
  `,
})
export class Pagination {
  readonly pageIndex = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly loading = input(false);
  readonly pageChange = output<number>();

  /* aria-disabled instead of disabled: a disabled button drops keyboard focus to <body>. */
  protected readonly canGoBack = computed(() => !this.loading() && this.pageIndex() > 1);
  protected readonly canGoForward = computed(
    () => !this.loading() && this.pageIndex() < this.totalPages(),
  );

  protected go(page: number, allowed: boolean): void {
    if (allowed) this.pageChange.emit(page);
  }
}
