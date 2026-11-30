import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { resolveBackendUrl } from '../../core/utils/files';

/*
 * Plain <img> instead of NgOptimizedImage: sources are user uploads of unknown size served by the
 * backend, so ngSrc's required intrinsic dimensions cannot be known up front.
 */
@Component({
  selector: 'app-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (url()) {
      <img
        [src]="url()"
        [alt]="alt() ?? name()"
        class="shrink-0 rounded-full border border-slate-200 bg-slate-100 object-cover"
        [style.width.px]="size()"
        [style.height.px]="size()"
      />
    } @else {
      <span
        class="inline-flex shrink-0 items-center justify-center rounded-full bg-brand-100 font-semibold text-brand-800"
        [style.width.px]="size()"
        [style.height.px]="size()"
        [style.font-size.px]="size() * 0.4"
        aria-hidden="true"
        >{{ initial() }}</span
      >
    }
  `,
})
export class Avatar {
  readonly imagePath = input<string | null | undefined>(null);
  readonly name = input.required<string>();
  readonly size = input(40);
  /** Pass `""` when the name is already shown next to the picture, so it isn't read twice. */
  readonly alt = input<string | null>(null);

  protected readonly url = computed(() => resolveBackendUrl(this.imagePath()));
  protected readonly initial = computed(() => this.name().trim().charAt(0) || '?');
}
