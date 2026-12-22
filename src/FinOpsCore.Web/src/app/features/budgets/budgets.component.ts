import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BudgetAlert, BudgetsOverview } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-budgets',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, DecimalPipe],
  template: `
    <h1>Budgets & Spend Governance</h1>
    <p class="muted">Threshold governance with automated Warning (&ge; 80%) and Breach (&ge; 100%) alerts.</p>

    <div class="grid">
      <div class="card">
        <h2>Configure Cost Center Budget</h2>
        <form [formGroup]="form" (ngSubmit)="saveBudget()" class="budget-form">
          <input formControlName="costCenterCode" placeholder="Cost Center Code (e.g. CC-PLATFORM)" />
          <input formControlName="costCenterName" placeholder="Cost Center Name" />
          <div class="row">
            <input type="number" formControlName="periodYear" placeholder="Year" />
            <input type="number" formControlName="periodMonth" placeholder="Month (1-12)" />
          </div>
          <input type="number" formControlName="monthlyLimitUsd" placeholder="Monthly Limit (USD)" />
          <button class="btn" type="submit" [disabled]="form.invalid">Save Budget</button>
        </form>
      </div>

      <div class="card">
        <h2>Active Governance Alerts</h2>
        @for (alert of overview()?.alerts ?? []; track alert.id) {
          <div class="alert-item">
            <div class="alert-content">
              <span class="badge" [ngClass]="'badge-' + alert.severity.toLowerCase()">{{ alert.severity }}</span>
              <span>{{ alert.message }}</span>
            </div>
            @if (!alert.isAcknowledged) {
              <button class="btn btn-secondary btn-sm" type="button" (click)="acknowledge(alert)">Acknowledge</button>
            } @else {
              <span class="badge badge-healthy">Acknowledged</span>
            }
          </div>
        } @empty {
          <p class="muted">No active budget threshold alerts.</p>
        }
      </div>
    </div>

    <div class="card" style="margin-top: 1rem;">
      <h2>Cost Center Utilization</h2>
      <table>
        <thead>
          <tr><th>Cost Center</th><th>Period</th><th>Actual Spend</th><th>Monthly Limit</th><th>Utilization</th><th>Status</th></tr>
        </thead>
        <tbody>
          @for (b of overview()?.budgets ?? []; track b.budgetId) {
            <tr>
              <td><strong>{{ b.costCenterCode }}</strong> - {{ b.costCenterName }}</td>
              <td>{{ b.periodYear }}-{{ b.periodMonth }}</td>
              <td>{{ b.actualSpendUsd | currency:'USD' }}</td>
              <td>{{ b.monthlyLimitUsd | currency:'USD' }}</td>
              <td>
                <div class="utilization-cell">
                  <span>{{ b.utilizationPct | number:'1.1-2' }}%</span>
                  <div class="progress-track">
                    <div
                      class="progress-fill"
                      [ngClass]="'fill-' + b.governanceStatus.toLowerCase()"
                      [style.width.%]="clampUtilization(b.utilizationPct)">
                    </div>
                  </div>
                </div>
              </td>
              <td><span class="badge" [ngClass]="'badge-' + b.governanceStatus.toLowerCase()">{{ b.governanceStatus }}</span></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    h1 { margin: 0; font-size: 1.5rem; }
    h2 { margin-top: 0; font-size: 1.1rem; }
    .muted { color: var(--muted); }
    .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(340px, 1fr)); gap: 1rem; margin-top: 1rem; }
    .budget-form { display: flex; flex-direction: column; gap: 0.7rem; }
    .row { display: grid; grid-template-columns: 1fr 1fr; gap: 0.6rem; }
    .alert-item { display: flex; align-items: center; justify-content: space-between; gap: 0.65rem; padding: 0.6rem 0; border-bottom: 1px solid var(--border); }
    .alert-content { display: flex; align-items: center; gap: 0.65rem; flex: 1; }
    .btn-sm { padding: 0.3rem 0.65rem; font-size: 0.8rem; }
    .utilization-cell { display: flex; flex-direction: column; gap: 0.35rem; min-width: 120px; }
    .progress-track { width: 100%; height: 8px; background: var(--surface-alt); border-radius: 999px; overflow: hidden; border: 1px solid var(--border); }
    .progress-fill { height: 100%; border-radius: 999px; transition: width 0.25s ease; }
    .fill-healthy { background: var(--success); }
    .fill-warning { background: var(--warning); }
    .fill-breach { background: var(--danger); }
  `],
})
export class BudgetsComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly overview = signal<BudgetsOverview | null>(null);

  readonly form = this.fb.nonNullable.group({
    costCenterCode: ['CC-PLATFORM', Validators.required],
    costCenterName: ['Core Platform & SRE', Validators.required],
    periodYear: [2026, [Validators.required, Validators.min(2020)]],
    periodMonth: [12, [Validators.required, Validators.min(1), Validators.max(12)]],
    monthlyLimitUsd: [5000, [Validators.required, Validators.min(1)]],
    warningThresholdPct: [80],
    breachThresholdPct: [100],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getBudgetsOverview().subscribe({
      next: (data) => this.overview.set(data),
    });
  }

  saveBudget(): void {
    if (this.form.invalid) return;
    this.api.upsertBudget(this.form.getRawValue()).subscribe({
      next: () => this.load(),
    });
  }

  acknowledge(alert: BudgetAlert): void {
    this.api.acknowledgeAlert(alert.id).subscribe({
      next: (updated) => {
        this.overview.update((curr) =>
          curr
            ? {
                ...curr,
                alerts: curr.alerts.map((a) => (a.id === updated.id ? updated : a)),
              }
            : curr
        );
        this.toast.showSuccess('Alert acknowledged', updated.costCenterCode || updated.message);
      },
    });
  }

  clampUtilization(pct: number): number {
    return Math.min(100, Math.max(0, pct));
  }
}
