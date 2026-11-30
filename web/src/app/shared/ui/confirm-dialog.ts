import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';

import { ConfirmService } from '../../core/ui/confirm.service';
import { Modal } from './modal';

@Component({
  selector: 'app-confirm-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Modal],
  template: `
    @if (request(); as req) {
      <app-modal
        [open]="true"
        (openChange)="!$event && confirm.settle(req.id, false)"
        [heading]="req.title"
        size="sm"
      >
        <p class="whitespace-pre-line text-slate-700">{{ req.message }}</p>
        <ng-container modal-footer>
          <button type="button" class="btn btn-secondary" (click)="confirm.settle(req.id, false)">
            {{ req.cancelText }}
          </button>
          <button
            type="button"
            class="btn"
            [class.btn-danger]="req.tone === 'danger'"
            [class.btn-primary]="req.tone === 'primary'"
            (click)="confirm.settle(req.id, true)"
          >
            {{ req.confirmText }}
          </button>
        </ng-container>
      </app-modal>
    }
  `,
})
export class ConfirmDialog {
  protected readonly confirm = inject(ConfirmService);
  protected readonly request = computed(() => this.confirm.current());
}
