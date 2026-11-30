import { Injector, afterNextRender, effect, inject } from '@angular/core';

/**
 * Pages that swap views with @switch/@if destroy the button the user just pressed, which drops
 * keyboard focus to <body> (WCAG 2.4.3). Call this in a constructor with the id of the element
 * that heads each view (give it tabindex="-1"); when the view changes and focus was lost, focus
 * moves there. Focus that is still on a live element, such as a search box, is left alone.
 */
export function focusOnViewChange(targetId: () => string | null): void {
  const injector = inject(Injector);
  let previous: string | null | undefined;

  effect(() => {
    const id = targetId();
    const changed = previous !== undefined && id !== previous;
    previous = id;
    if (!changed || !id) return;

    afterNextRender(
      () => {
        const active = document.activeElement;
        const focusLost = !active || active === document.body || !active.isConnected;
        if (focusLost) document.getElementById(id)?.focus();
      },
      { injector },
    );
  });
}
