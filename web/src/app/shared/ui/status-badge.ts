import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { statusLabel } from '../../core/utils/labels';

@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge" [class.badge-green]="active()" [class.badge-gray]="!active()">{{
    label()
  }}</span>`,
})
export class StatusBadge {
  readonly status = input<string | null | undefined>(null);
  protected readonly active = computed(() => this.status() === 'ACTIVE');
  protected readonly label = computed(() => statusLabel(this.status()));
}
