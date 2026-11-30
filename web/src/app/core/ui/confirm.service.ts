import { Injectable, signal } from '@angular/core';

export interface ConfirmOptions {
  title?: string;
  message: string;
  confirmText?: string;
  cancelText?: string;
  tone?: 'danger' | 'primary';
}

export interface ConfirmRequest extends Required<ConfirmOptions> {
  readonly id: number;
}

interface QueuedConfirm {
  request: ConfirmRequest;
  resolve: (confirmed: boolean) => void;
}

/** Promise-based replacement for window.confirm, rendered by the ConfirmDialog in the root. */
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly currentState = signal<ConfirmRequest | null>(null);
  private readonly queue: QueuedConfirm[] = [];
  private resolveCurrent: ((confirmed: boolean) => void) | null = null;
  private nextId = 1;

  readonly current = this.currentState.asReadonly();

  confirm(options: ConfirmOptions | string): Promise<boolean> {
    const normalized = typeof options === 'string' ? { message: options } : options;
    return new Promise((resolve) => {
      this.queue.push({
        request: {
          id: this.nextId++,
          title: normalized.title ?? 'ยืนยันการทำรายการ',
          message: normalized.message,
          confirmText: normalized.confirmText ?? 'ยืนยัน',
          cancelText: normalized.cancelText ?? 'ยกเลิก',
          tone: normalized.tone ?? 'danger',
        },
        resolve,
      });
      this.showNext();
    });
  }

  settle(id: number, confirmed: boolean): void {
    if (this.currentState()?.id !== id) return;
    const resolve = this.resolveCurrent;
    this.currentState.set(null);
    this.resolveCurrent = null;
    resolve?.(confirmed);
    this.showNext();
  }

  private showNext(): void {
    if (this.currentState()) return;
    const next = this.queue.shift();
    if (!next) return;
    this.currentState.set(next.request);
    this.resolveCurrent = next.resolve;
  }
}
