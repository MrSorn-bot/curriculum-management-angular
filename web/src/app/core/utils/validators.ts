import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Group validator: `password` and `confirmPassword` must match once both are filled. */
export function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value as string | undefined;
  const confirm = group.get('confirmPassword')?.value as string | undefined;
  return password && confirm && password !== confirm ? { passwordMismatch: true } : null;
}
