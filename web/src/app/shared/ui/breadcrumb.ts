import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export interface BreadcrumbItem {
  label: string;
  link?: string | (string | number)[];
}

@Component({
  selector: 'app-breadcrumb',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <nav class="mb-4 text-sm text-slate-600" aria-label="Breadcrumb">
      <ol class="flex flex-wrap items-center gap-1.5">
        @for (item of items(); track $index) {
          @if ($index > 0) {
            <li aria-hidden="true" class="text-slate-500">/</li>
          }
          <li>
            @if (item.link && !$last) {
              <a class="link" [routerLink]="item.link">{{ item.label }}</a>
            } @else {
              <span [attr.aria-current]="$last ? 'page' : null" class="text-slate-800">{{
                item.label
              }}</span>
            }
          </li>
        }
      </ol>
    </nav>
  `,
})
export class Breadcrumb {
  readonly items = input.required<BreadcrumbItem[]>();
}
