import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  effect,
  inject,
  input,
  model,
  viewChild,
} from '@angular/core';

import { ToastService } from '../../core/ui/toast.service';
import { Icon } from './icon';

let nextModalId = 1;

/**
 * Native <dialog> gives focus trapping, Escape-to-close and inert background for free.
 * Content goes in the default slot; buttons in `[modal-footer]`.
 *
 * Everything outside an open modal is inert, including the app's toast region, so the modal
 * repeats toast text in its own live region to keep it announced (WCAG 4.1.3).
 */
@Component({
  selector: 'app-modal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <dialog
      #dialog
      class="m-auto w-[calc(100%-2rem)] rounded-2xl border-0 bg-white p-0 shadow-2xl backdrop:bg-slate-950/50"
      [class]="widthClass()"
      [attr.aria-labelledby]="titleId"
      (close)="open.set(false)"
      (click)="onBackdropClick($event)"
    >
      @if (open()) {
        <div class="flex max-h-[90dvh] flex-col">
          <header class="flex items-start gap-3 border-b border-slate-200 px-5 py-4">
            <div class="min-w-0 flex-1">
              <h2 [id]="titleId" class="text-lg font-bold text-slate-900">{{ heading() }}</h2>
              @if (description()) {
                <p class="mt-0.5 text-sm text-slate-600">{{ description() }}</p>
              }
            </div>
            <button type="button" class="btn btn-ghost btn-sm" aria-label="ปิด" (click)="close()">
              <app-icon name="x" />
            </button>
          </header>
          <div class="min-h-0 flex-1 overflow-y-auto px-5 py-4">
            <ng-content />
          </div>
          <footer
            class="flex flex-wrap justify-end gap-2 border-t border-slate-200 px-5 py-3 empty:hidden"
          >
            <ng-content select="[modal-footer]" />
          </footer>
          <div class="sr-only" aria-live="polite">
            @for (msg of toast.messages(); track msg.id) {
              <p>{{ msg.message }}</p>
            }
          </div>
        </div>
      }
    </dialog>
  `,
})
export class Modal {
  readonly open = model(false);
  readonly heading = input.required<string>();
  readonly description = input('');
  readonly size = input<'sm' | 'md' | 'lg' | 'xl' | 'full'>('md');

  protected readonly titleId = `modal-title-${nextModalId++}`;
  protected readonly toast = inject(ToastService);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  protected readonly widthClass = () =>
    ({
      sm: 'max-w-md',
      md: 'max-w-2xl',
      lg: 'max-w-4xl',
      xl: 'max-w-6xl',
      full: 'max-w-[96vw]',
    })[this.size()];

  constructor() {
    effect(() => {
      const element = this.dialog().nativeElement;
      if (this.open() && !element.open) element.showModal();
      if (!this.open() && element.open) element.close();
    });

    /*
     * Callers often remove the modal with @if instead of setting open=false. Closing the dialog
     * before it leaves the DOM lets the browser return focus to the opener (WCAG 2.4.3).
     */
    inject(DestroyRef).onDestroy(() => {
      const element = this.dialog().nativeElement;
      if (element.open) element.close();
    });
  }

  close(): void {
    this.open.set(false);
  }

  protected onBackdropClick(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) this.close();
  }
}
