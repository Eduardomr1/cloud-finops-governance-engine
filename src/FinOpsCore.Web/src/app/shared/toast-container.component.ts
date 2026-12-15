import { Component, inject } from '@angular/core';
import { ToastService } from '../core/services/toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  template: `
    <section class="toast-stack" aria-label="Notifications">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          class="toast"
          [class.toast-success]="toast.type === 'success'"
          [class.toast-error]="toast.type === 'error'"
          [attr.role]="toast.type === 'error' ? 'alert' : 'status'"
          [attr.aria-live]="toast.type === 'error' ? 'assertive' : 'polite'"
        >
          <div class="toast-body">
            <strong class="toast-title">{{ toast.title }}</strong>
            @if (toast.detail) {
              <p class="toast-detail">{{ toast.detail }}</p>
            }
          </div>
          <button
            type="button"
            class="toast-dismiss"
            aria-label="Dismiss notification"
            (click)="toastService.dismiss(toast.id)"
          >
            &times;
          </button>
        </div>
      }
    </section>
  `,
  styles: [`
    .toast-stack {
      position: fixed;
      top: 1.25rem;
      right: 1.25rem;
      z-index: 1000;
      display: flex;
      flex-direction: column;
      gap: 0.65rem;
      width: min(380px, calc(100vw - 2rem));
      pointer-events: none;
    }

    .toast {
      pointer-events: auto;
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 0.75rem;
      background: var(--surface);
      color: var(--text);
      border: 1px solid var(--border);
      border-left-width: 4px;
      border-radius: 10px;
      padding: 0.85rem 1rem;
      box-shadow: 0 10px 25px rgba(0, 0, 0, 0.35);
    }

    .toast-success {
      border-left-color: var(--success);
    }

    .toast-error {
      border-left-color: var(--danger);
    }

    .toast-body {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
      min-width: 0;
    }

    .toast-title {
      font-size: 0.9rem;
      font-weight: 600;
      line-height: 1.3;
    }

    .toast-detail {
      margin: 0;
      font-size: 0.82rem;
      color: var(--muted);
      line-height: 1.35;
      word-break: break-word;
    }

    .toast-dismiss {
      background: transparent;
      border: none;
      color: var(--muted);
      font-size: 1.15rem;
      line-height: 1;
      cursor: pointer;
      padding: 0.1rem 0.25rem;
      border-radius: 4px;
    }

    .toast-dismiss:hover {
      color: var(--text);
      background: var(--surface-alt);
    }
  `],
})
export class ToastContainerComponent {
  protected readonly toastService = inject(ToastService);
}
