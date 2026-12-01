import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface PieChartItem {
  name: string;
  credits: number;
  percentage: number;
}

export const ACCENT_COLORS = [
  'var(--color-accent-1)',
  'var(--color-accent-2)',
  'var(--color-accent-3)',
  'var(--color-accent-4)',
  'var(--color-accent-5)',
] as const;

export function accentColor(index: number): string {
  return ACCENT_COLORS[index % ACCENT_COLORS.length];
}

const CENTER = 100;
const RADIUS = 88;

function polar(angle: number) {
  const radians = (angle * Math.PI) / 180;
  return { x: CENTER + RADIUS * Math.cos(radians), y: CENTER + RADIUS * Math.sin(radians) };
}

function percentLabel(value: number): string {
  const rounded = Math.round(value * 10) / 10;
  return Number.isInteger(rounded) ? `${rounded}%` : `${rounded.toFixed(1)}%`;
}

/** Share of a whole (credits by default); the legend carries the same data as text. */
@Component({
  selector: 'app-pie-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <figure class="flex flex-col items-center gap-4 sm:flex-row sm:items-start">
      <svg
        viewBox="0 0 200 200"
        class="h-44 w-44 shrink-0"
        role="img"
        [attr.aria-label]="summary()"
      >
        @for (slice of slices(); track slice.name) {
          @if (slice.full) {
            <circle [attr.cx]="100" [attr.cy]="100" [attr.r]="88" [attr.fill]="slice.color">
              <title>{{ slice.title }}</title>
            </circle>
          } @else {
            <path [attr.d]="slice.path" [attr.fill]="slice.color" stroke="white" stroke-width="2">
              <title>{{ slice.title }}</title>
            </path>
          }
        }
      </svg>
      <figcaption class="w-full">
        <ul class="space-y-1.5 text-sm">
          @for (slice of slices(); track slice.name) {
            <li class="flex items-center gap-2">
              <span class="h-3 w-3 shrink-0 rounded-sm" [style.background]="slice.color"></span>
              <span class="min-w-0 flex-1 text-slate-700">{{ slice.name }}</span>
              <span class="font-semibold text-slate-900">{{ slice.credits }} {{ unit() }}</span>
              <span class="w-14 text-right text-slate-600">{{ slice.label }}</span>
            </li>
          }
        </ul>
      </figcaption>
    </figure>
  `,
})
export class PieChart {
  readonly items = input.required<PieChartItem[]>();
  /** Short unit for the legend; `unitTitle` is the long form used in tooltips and the label. */
  readonly unit = input('นก.');
  readonly unitTitle = input('หน่วยกิต');

  protected readonly slices = computed(() => {
    let start = -90;
    const items = this.items();
    return items.map((item, index) => {
      const sweep = item.percentage * 3.6;
      const end = start + sweep;
      const a = polar(start);
      const b = polar(end);
      const path = `M ${CENTER} ${CENTER} L ${a.x} ${a.y} A ${RADIUS} ${RADIUS} 0 ${sweep > 180 ? 1 : 0} 1 ${b.x} ${b.y} Z`;
      start = end;
      const label = percentLabel(item.percentage);
      return {
        ...item,
        path,
        label,
        full: items.length === 1,
        color: accentColor(index),
        title: `${item.name} — ${item.credits} ${this.unitTitle()} — ${label}`,
      };
    });
  });

  protected readonly summary = computed(() =>
    this.slices()
      .map((s) => s.title)
      .join(', '),
  );
}
