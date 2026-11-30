import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

import { ToastService } from '../../core/ui/toast.service';
import { Icon } from './icon';

@Component({
  selector: 'app-toast-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div
      class="pointer-events-none fixed inset-x-0 top-4 z-[100] flex flex-col items-center gap-2 px-4 sm:items-end"
      aria-live="polite"
    >
      @for (msg of toast.messages(); track msg.id) {
        <div
          class="pointer-events-auto flex w-full max-w-md items-start gap-3 rounded-xl border px-4 py-3 shadow-lg"
          [class.border-green-200]="msg.type === 'success'"
          [class.bg-green-50]="msg.type === 'success'"
          [class.text-green-900]="msg.type === 'success'"
          [class.border-red-200]="msg.type === 'error'"
          [class.bg-red-50]="msg.type === 'error'"
          [class.text-red-900]="msg.type === 'error'"
          [class.border-blue-200]="msg.type === 'info'"
          [class.bg-blue-50]="msg.type === 'info'"
          [class.text-blue-900]="msg.type === 'info'"
          [attr.role]="msg.type === 'error' ? 'alert' : 'status'"
        >
          <app-icon [name]="msg.type === 'success' ? 'check' : 'alert'" class="mt-0.5" />
          <p class="min-w-0 flex-1 text-sm font-medium break-words">{{ msg.message }}</p>
          <button
            type="button"
            class="rounded p-0.5 opacity-70 hover:opacity-100"
            aria-label="ปิดข้อความ"
            (click)="toast.dismiss(msg.id)"
          >
            <app-icon name="x" [size]="16" />
          </button>
        </div>
      }
    </div>
  `,
})
export class ToastHost {
  protected readonly toast = inject(ToastService);
}
