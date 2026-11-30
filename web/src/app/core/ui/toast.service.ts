import { Injectable, signal } from '@angular/core';

export type ToastType = 'success' | 'error' | 'info';

export interface ToastMessage {
  readonly id: number;
  readonly type: ToastType;
  readonly message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly messagesState = signal<ToastMessage[]>([]);
  private nextId = 1;

  readonly messages = this.messagesState.asReadonly();

  success(message: string): void {
    this.show('success', message);
  }

  error(message: string): void {
    this.show('error', message, 7000);
  }

  info(message: string): void {
    this.show('info', message);
  }

  dismiss(id: number): void {
    this.messagesState.update((list) => list.filter((m) => m.id !== id));
  }

  private show(type: ToastType, message: string, timeout = 5000): void {
    const normalized = message.trim();
    if (!normalized) return;
    const id = this.nextId++;
    this.messagesState.update((list) => [...list, { id, type, message: normalized }]);
    if (timeout > 0) setTimeout(() => this.dismiss(id), timeout);
  }
}
