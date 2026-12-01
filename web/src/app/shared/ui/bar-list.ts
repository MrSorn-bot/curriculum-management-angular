import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface BarListItem {
  label: string;
  /** Secondary text shown after the label, e.g. the parent group. */
  hint?: string | null;
  value: number;
}

/**
 * Single-series horizontal bars with the value printed beside each bar,
 * so the numbers stay readable without relying on color or hover.
 */
@Component({
  selector: 'app-bar-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ul class="space-y-2.5 text-sm" [attr.aria-label]="label()">
      @for (row of rows(); track row.key) {
        <li [title]="row.title">
          <div class="mb-1 flex items-baseline gap-2">
            <span class="min-w-0 flex-1 truncate text-slate-700">
              {{ row.label }}
              @if (row.hint) {
                <span class="text-slate-500">· {{ row.hint }}</span>
              }
            </span>
            <span class="shrink-0 font-semibold text-slate-900">{{ row.value }} {{ unit() }}</span>
          </div>
          <div class="h-2 rounded-full bg-slate-100" aria-hidden="true">
            <div
              class="h-2 rounded-full"
              [class.bg-accent-1]="!row.other"
              [class.bg-slate-400]="row.other"
              [style.width.%]="row.width"
            ></div>
          </div>
        </li>
      }
    </ul>
  `,
})
export class BarList {
  readonly items = input.required<BarListItem[]>();
  /** Accessible name for the list, e.g. "รายวิชาตามหมวดวิชา". */
  readonly label = input.required<string>();
  readonly unit = input('');
  /** Rows beyond this are folded into one "อื่น ๆ" row instead of getting their own bar. */
  readonly limit = input(8);

  protected readonly rows = computed(() => {
    const sorted = [...this.items()].sort((a, b) => b.value - a.value);
    const limit = this.limit();
    const shown = sorted.slice(0, limit).map((item, index) => ({
      ...item,
      key: `${index}-${item.label}`,
      other: false,
    }));
    const rest = sorted.slice(limit);
    if (rest.length > 0) {
      shown.push({
        label: `อื่น ๆ (${rest.length} รายการ)`,
        hint: null,
        value: rest.reduce((sum, item) => sum + item.value, 0),
        key: 'other',
        other: true,
      });
    }
    const max = Math.max(1, ...shown.map((row) => row.value));
    return shown.map((row) => ({
      ...row,
      width: (row.value / max) * 100,
      title: `${row.label}${row.hint ? ` (${row.hint})` : ''}: ${row.value} ${this.unit()}`.trim(),
    }));
  });
}
