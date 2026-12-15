import { Injectable, signal } from '@angular/core';

export type ToastType = 'success' | 'error';

export interface ToastMessage {
  id: number;
  type: ToastType;
  title: string;
  detail?: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly _toasts = signal<ToastMessage[]>([]);
  private nextId = 1;

  readonly toasts = this._toasts.asReadonly();

  showSuccess(title: string, detail?: string, durationMs = 4500): number {
    return this.addToast('success', title, detail, durationMs);
  }

  showError(title: string, detail?: string, durationMs = 7000): number {
    return this.addToast('error', title, detail, durationMs);
  }

  dismiss(id: number): void {
    this._toasts.update((items) => items.filter((item) => item.id !== id));
  }

  private addToast(
    type: ToastType,
    title: string,
    detail: string | undefined,
    durationMs: number,
  ): number {
    const id = this.nextId++;
    const toast: ToastMessage = { id, type, title, detail };
    this._toasts.update((items) => [...items, toast]);

    if (durationMs > 0) {
      setTimeout(() => this.dismiss(id), durationMs);
    }

    return id;
  }
}
