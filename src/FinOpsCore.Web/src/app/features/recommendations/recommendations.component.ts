import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Recommendation, SavingsSummary } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-recommendations',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DecimalPipe],
  template: `
    <div class="header-row">
      <div>
        <h1>Idle Resource Optimization</h1>
        <p class="muted">Projected monthly savings: <strong>{{ totalPendingMonthly() | currency:'USD' }}</strong></p>
      </div>
      <div class="filters">
        <select [ngModel]="providerFilter()" (ngModelChange)="providerFilter.set($event); load()">
          <option value="ALL">All Providers</option>
          <option value="AWS">AWS</option>
          <option value="Azure">Azure</option>
          <option value="GCP">GCP</option>
        </select>
        <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event); load()">
          <option value="ALL">All Statuses</option>
          <option value="Pending">Pending</option>
          <option value="Applied">Applied</option>
        </select>
      </div>
    </div>

    @if (savingsSummary(); as summary) {
      <section class="kpi-grid" aria-label="Savings Summary">
        <div class="card kpi" data-testid="kpi-pending-monthly">
          <span class="label">Pending Monthly Savings</span>
          <strong class="value">{{ summary.pendingMonthlyUsd | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi" data-testid="kpi-realized-monthly">
          <span class="label">Realized Monthly Savings</span>
          <strong class="value savings">{{ summary.realizedMonthlyUsd | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi" data-testid="kpi-realized-annual">
          <span class="label">Realized Annual Savings</span>
          <strong class="value savings">{{ summary.realizedAnnualUsd | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi" data-testid="kpi-capture-rate">
          <span class="label">Savings Capture Rate %</span>
          <strong class="value">{{ summary.captureRatePct | number:'1.1-1' }}%</strong>
        </div>
      </section>
    }

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Provider</th>
            <th>Resource</th>
            <th>Category</th>
            <th>Recommendation</th>
            <th>Monthly Savings</th>
            <th>Annual Savings</th>
            <th>Status</th>
            <th>Action</th>
          </tr>
        </thead>
        <tbody>
          @for (rec of recommendations(); track rec.id) {
            <tr>
              <td><span class="badge" [ngClass]="'badge-' + rec.provider.toLowerCase()">{{ rec.provider }}</span></td>
              <td>
                <div><strong>{{ rec.resourceName }}</strong></div>
                <small class="muted">{{ rec.resourceType }}</small>
              </td>
              <td>{{ rec.category }}</td>
              <td>
                <div>{{ rec.title }}</div>
                <small class="muted">{{ rec.rationale }}</small>
              </td>
              <td class="savings">{{ rec.estimatedMonthlySavingsUsd | currency:'USD' }}</td>
              <td>{{ rec.estimatedAnnualSavingsUsd | currency:'USD' }}</td>
              <td>
                <span class="badge" [ngClass]="rec.status === 'Applied' ? 'badge-healthy' : 'badge-warning'">
                  {{ rec.status }}
                </span>
              </td>
              <td>
                @if (rec.status === 'Pending') {
                  <button class="btn" (click)="apply(rec)">Apply</button>
                  <button class="btn btn-dismiss" (click)="dismiss(rec)">Dismiss</button>
                } @else {
                  <small class="muted">{{ rec.status === 'Dismissed' ? 'Dismissed' : 'By' }} {{ rec.appliedBy }}</small>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="8" class="muted">No optimization recommendations found.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: center; gap: 1rem; margin-bottom: 1.5rem; flex-wrap: wrap; }
    h1 { margin: 0; font-size: 1.5rem; }
    .muted { color: var(--muted); }
    .filters { display: flex; gap: 0.6rem; }
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 1.5rem; }
    .kpi { display: flex; flex-direction: column; gap: 0.4rem; }
    .label { color: var(--muted); font-size: 0.82rem; text-transform: uppercase; }
    .value { font-size: 1.6rem; }
    .savings { color: var(--success); font-weight: 600; }
  `],
})
export class RecommendationsComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);
  private readonly toast = inject(ToastService);

  readonly recommendations = signal<Recommendation[]>([]);
  readonly savingsSummary = signal<SavingsSummary | null>(null);
  readonly providerFilter = signal<string>('ALL');
  readonly statusFilter = signal<string>('ALL');

  readonly totalPendingMonthly = computed(() =>
    this.recommendations()
      .filter((r) => r.status === 'Pending')
      .reduce((acc, r) => acc + r.estimatedMonthlySavingsUsd, 0)
  );

  ngOnInit(): void {
    this.load();
    this.loadSavingsSummary();
  }

  load(): void {
    this.api.getRecommendations(this.providerFilter(), this.statusFilter()).subscribe({
      next: (items) => this.recommendations.set(items),
    });
  }

  loadSavingsSummary(): void {
    this.api.getSavingsSummary().subscribe({
      next: (summary) => this.savingsSummary.set(summary),
    });
  }

  apply(rec: Recommendation): void {
    this.api.applyRecommendation(rec.id, 'finops-lead@finopscore.io').subscribe({
      next: (updated) => {
        this.recommendations.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
        this.toast.showSuccess('Recommendation applied', updated.title);
        this.loadSavingsSummary();
      },
    });
  }

  dismiss(rec: Recommendation): void {
    this.api.dismissRecommendation(rec.id, 'finops-lead@finopscore.io').subscribe({
      next: (updated) => {
        this.recommendations.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
        this.toast.showSuccess('Recommendation dismissed', updated.title);
        this.loadSavingsSummary();
      },
    });
  }
}
