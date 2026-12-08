import { ComponentFixture, TestBed } from '@angular/core/testing';

import { BarList, BarListItem } from './bar-list';

describe('BarList', () => {
  let fixture: ComponentFixture<BarList>;

  async function render(items: BarListItem[], options: { limit?: number; unit?: string } = {}) {
    fixture = TestBed.createComponent(BarList);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('label', 'รายวิชาตามหมวดวิชา');
    if (options.limit !== undefined) fixture.componentRef.setInput('limit', options.limit);
    if (options.unit !== undefined) fixture.componentRef.setInput('unit', options.unit);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  /** Visible text of each row, one space between elements (Angular strips it between tags). */
  const rowTexts = (el: HTMLElement) =>
    [...el.querySelectorAll('li')].map((li) => {
      const walker = document.createTreeWalker(li, NodeFilter.SHOW_TEXT);
      const parts: string[] = [];
      while (walker.nextNode()) {
        const part = walker.currentNode.textContent?.replace(/\s+/g, ' ').trim();
        if (part) parts.push(part);
      }
      return parts.join(' ');
    });

  it('lists rows from largest to smallest with the value and unit printed beside each', async () => {
    const el = await render(
      [
        { label: 'วิชาเลือก', value: 2 },
        { label: 'วิชาบังคับ', value: 9 },
        { label: 'วิชาเลือกเสรี', value: 5 },
      ],
      { unit: 'วิชา' },
    );

    expect(rowTexts(el)).toEqual(['วิชาบังคับ 9 วิชา', 'วิชาเลือกเสรี 5 วิชา', 'วิชาเลือก 2 วิชา']);
  });

  it('names the list for screen readers', async () => {
    const el = await render([{ label: 'วิชาบังคับ', value: 1 }]);

    expect(el.querySelector('ul')?.getAttribute('aria-label')).toBe('รายวิชาตามหมวดวิชา');
  });

  it('shows the hint after the label and in the tooltip', async () => {
    const el = await render([{ label: 'วิชาบังคับ', hint: 'วิทยาการคอมพิวเตอร์', value: 4 }], {
      unit: 'วิชา',
    });

    expect(rowTexts(el)[0]).toBe('วิชาบังคับ · วิทยาการคอมพิวเตอร์ 4 วิชา');
    expect(el.querySelector('li')?.getAttribute('title')).toBe('วิชาบังคับ (วิทยาการคอมพิวเตอร์): 4 วิชา');
  });

  it('folds rows past the limit into one "อื่น ๆ" row holding their total', async () => {
    const el = await render(
      [
        { label: 'A', value: 10 },
        { label: 'B', value: 8 },
        { label: 'C', value: 3 },
        { label: 'D', value: 2 },
      ],
      { limit: 2 },
    );

    const rows = rowTexts(el);
    expect(rows).toHaveLength(3);
    expect(rows[2]).toBe('อื่น ๆ (2 รายการ) 5');
  });

  it('does not add an "อื่น ๆ" row when everything fits', async () => {
    const el = await render([
      { label: 'A', value: 1 },
      { label: 'B', value: 1 },
    ]);

    expect(rowTexts(el).some((text) => text?.startsWith('อื่น ๆ'))).toBe(false);
  });

  it('sizes bars relative to the largest row', async () => {
    const el = await render([
      { label: 'A', value: 8 },
      { label: 'B', value: 2 },
    ]);

    const widths = [...el.querySelectorAll<HTMLElement>('li [aria-hidden] > div')].map(
      (bar) => bar.style.width,
    );
    expect(widths).toEqual(['100%', '25%']);
  });

  it('renders zero-valued rows without dividing by zero', async () => {
    const el = await render([{ label: 'A', value: 0 }]);

    expect(el.querySelector<HTMLElement>('li [aria-hidden] > div')?.style.width).toBe('0%');
  });

  it('renders an empty list for no items', async () => {
    const el = await render([]);

    expect(el.querySelectorAll('li')).toHaveLength(0);
  });
});
