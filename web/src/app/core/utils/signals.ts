import { Signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged } from 'rxjs';

/**
 * Follows `source` after it stops changing for `ms`, so search boxes do not fire a request per
 * keystroke. Must be called in an injection context (field initializer or constructor).
 */
export function debouncedSignal<T>(source: Signal<T>, ms = 400): Signal<T> {
  return toSignal(toObservable(source).pipe(debounceTime(ms), distinctUntilChanged()), {
    initialValue: source(),
  });
}

/** Converts an `<input type="number">` / `<select>` string value to a number or null. */
export function toNumberOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}
