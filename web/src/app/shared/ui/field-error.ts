import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';

import { fieldErrorId } from './form-a11y';

/** Shows its content under a field once the control is invalid and touched (or the form submitted). */
@Component({
  selector: 'app-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (control().invalid && (control().touched || submitted())) {
      <p class="field-error" role="alert" [attr.id]="errorId()"><ng-content /></p>
    }
  `,
})
export class FieldError {
  readonly control = input.required<AbstractControl>();
  readonly submitted = input(false);

  /** Matches the aria-describedby that FieldA11y puts on the field. */
  protected errorId(): string | null {
    return fieldErrorId(this.control());
  }
}
