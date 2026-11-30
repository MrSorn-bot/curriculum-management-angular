import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { Icon } from '../../shared/ui/icon';

@Component({
  selector: 'app-auth-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <main
      class="flex min-h-screen items-center justify-center bg-gradient-to-br from-brand-50 via-white to-slate-100 px-4 py-10"
    >
      <section class="card w-full max-w-md p-6 sm:p-8">
        <div class="mb-6 flex items-center gap-3">
          <span
            class="flex h-11 w-11 items-center justify-center rounded-xl bg-brand-700 text-white"
          >
            <app-icon name="graduation" [size]="22" />
          </span>
          <div>
            <h1 class="text-xl font-bold text-slate-900">{{ heading() }}</h1>
            <p class="text-sm text-slate-600">{{ subheading() }}</p>
          </div>
        </div>
        <ng-content />
      </section>
    </main>
  `,
})
export class AuthCard {
  readonly heading = input.required<string>();
  readonly subheading = input('');
}
