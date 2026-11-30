import {
  Directive,
  ElementRef,
  Injector,
  OnInit,
  afterNextRender,
  inject,
  input,
} from '@angular/core';
import { AbstractControl, FormGroupDirective, NgControl, Validators } from '@angular/forms';

/** Lets <app-field-error> find the id its field points at, without every template repeating it. */
const errorIds = new WeakMap<AbstractControl, string>();

export function fieldErrorId(control: AbstractControl): string | null {
  return errorIds.get(control) ?? null;
}

/**
 * Exposes a reactive-form field's state to assistive tech (WCAG 1.3.1, 3.3.1, 4.1.2):
 * aria-required from the required validator, and once the error is visible, aria-invalid plus
 * aria-describedby pointing at `<input id>-error`. Name your error element with that id, or
 * use <app-field-error>, which picks it up automatically.
 */
@Directive({
  selector:
    'input[formControlName], select[formControlName], textarea[formControlName], input[formControl], select[formControl], textarea[formControl]',
  host: {
    '[attr.aria-required]': 'isRequired() ? "true" : null',
    '[attr.aria-invalid]': 'showError() ? "true" : null',
    '[attr.aria-describedby]': 'describedBy()',
  },
})
export class FieldA11y implements OnInit {
  /** Extra invalid state the control can't see itself, such as a form-level "passwords differ". */
  readonly invalidWhen = input<boolean | null>(null);

  private readonly ngControl = inject(NgControl, { self: true });
  private readonly form = inject(FormGroupDirective, { optional: true });
  private readonly element: HTMLElement = inject(ElementRef).nativeElement;
  /** A hint the template already linked (static aria-describedby) stays linked. */
  private readonly hintIds = this.element.getAttribute('aria-describedby');
  private readonly errorId = this.element.id ? `${this.element.id}-error` : null;

  ngOnInit(): void {
    const control = this.ngControl.control;
    if (control && this.errorId) errorIds.set(control, this.errorId);
  }

  protected isRequired(): boolean {
    return this.ngControl.control?.hasValidator(Validators.required) ?? false;
  }

  protected showError(): boolean {
    const control = this.ngControl.control;
    if (!control) return false;
    const reached = control.touched || (this.form?.submitted ?? false);
    return (control.invalid && reached) || this.invalidWhen() === true;
  }

  protected describedBy(): string | null {
    const ids = [this.hintIds, this.showError() ? this.errorId : null].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }
}

/** After a failed submit, moves focus to the first invalid field instead of leaving it on Save. */
@Directive({
  selector: 'form[formGroup]',
  host: { '(submit)': 'focusFirstInvalid()' },
})
export class FormSubmitFocus {
  private readonly form = inject(FormGroupDirective);
  private readonly element: HTMLFormElement = inject(ElementRef).nativeElement;
  private readonly injector = inject(Injector);

  protected focusFirstInvalid(): void {
    if (this.form.valid) return;
    // Wait one render so aria-invalid reflects the submitted state before querying it.
    afterNextRender(
      () => this.element.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(),
      { injector: this.injector },
    );
  }
}

export const FORM_A11Y = [FieldA11y, FormSubmitFocus] as const;
