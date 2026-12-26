import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommitmentUtilizationReport } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';

@Component({
  selector: 'app-commitments',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DecimalPipe],
  template: `
    <div class="header-row">
      <div>
        <h1>Commitment &amp; Savings Plan Utilization</h1>
        <p class="muted">Track Reserved Instance and Savings Plan coverage, waste, and cross-cost-center reallocation recommendations.</p>
      </div>
      <div class="filters">
        <select [ngModel]="selectedProvider()" (ngModelChange)="onProviderChange($event)" aria-label="Commitment provider filter">
          <option value="ALL">All Providers</option>
          <option value="AWS">AWS</option>
          <option value="Azure">Azure</option>
          <option value="GCP">GCP</option>
        </select>
      </div>
    </div>

    @if (error()) {
      <div class="card error">{{ error() }}</div>
    }

    @if (report(); as r) {
      <section class="kpi-grid">
        <div class="card kpi">
          <span class="label">Overall Commitment Coverage</span>
          <strong class="value" data-testid="coverage-pct">{{ r.overallCoveragePct | number:'1.1-2' }}%</strong>
        </div>
        <div class="card kpi">
          <span class="label">Overall Commitment Utilization</span>
          <strong class="value" data-testid="utilization-pct">{{ r.overallUtilizationPct | number:'1.1-2' }}%</strong>
        </div>
        <div class="card kpi">
          <span class="label">Unused Commitment Waste</span>
          <strong class="value" [class.danger]="r.totalCommitmentWasteUsd > 0" data-testid="waste-usd">
            {{ r.totalCommitmentWasteUsd | currency:'USD':'symbol':'1.2-2' }}
          </strong>
        </div>
        <div class="card kpi">
          <span class="label">Realized Discount Savings</span>
          <strong class="value savings">{{ r.totalRealizedDiscountUsd | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
      </section>

      <section class="card section-gap">
        <h2>Reallocation Recommendations</h2>
        @if (r.reallocationRecommendations.length === 0) {
          <p class="muted">No unused commitment reallocation opportunities detected for the selected scope.</p>
        } @else {
          <table class="data-table">
            <thead>
              <tr>
                <th>Provider</th>
                <th>Category</th>
                <th>From Cost Center</th>
                <th>To Cost Center</th>
                <th>Reallocatable / Mo</th>
                <th>Recommendation</th>
              </tr>
            </thead>
            <tbody>
              @for (rec of r.reallocationRecommendations; track rec.sourceCostCenterCode + rec.targetCostCenterCode + rec.provider) {
                <tr>
                  <td>{{ rec.provider }}</td>
                  <td>{{ rec.serviceCategory }}</td>
                  <td><strong>{{ rec.sourceCostCenterCode }}</strong></td>
                  <td><strong>{{ rec.targetCostCenterCode }}</strong></td>
                  <td>{{ rec.reallocatableMonthlyUsd | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td>{{ rec.actionSummary }}</td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>

      <section class="card section-gap">
        <h2>Coverage &amp; Utilization Breakdown</h2>
        @if (r.breakdown.length === 0) {
          <p class="muted">No commitment-eligible spend found.</p>
        } @else {
          <table class="data-table">
            <thead>
              <tr>
                <th>Provider</th>
                <th>Category</th>
                <th>Cost Center</th>
                <th>Eligible Spend</th>
                <th>Coverage %</th>
                <th>Utilization %</th>
                <th>Unused Waste</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              @for (item of r.breakdown; track item.provider + item.serviceCategory + item.costCenterCode) {
                <tr>
                  <td>{{ item.provider }}</td>
                  <td>{{ item.serviceCategory }}</td>
                  <td>{{ item.costCenterCode }} — {{ item.costCenterName }}</td>
                  <td>{{ item.eligibleEffectiveSpendUsd | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td>{{ item.coveragePct | number:'1.1-2' }}%</td>
                  <td>{{ item.utilizationPct | number:'1.1-2' }}%</td>
                  <td>{{ item.unusedCommitmentUsd | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td><span class="badge">{{ item.recommendedAction }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    }
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: flex-start; gap: 1rem; margin-bottom: 1.25rem; flex-wrap: wrap; }
    .filters { display: flex; gap: 0.75rem; align-items: center; }
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; }
    .kpi { display: flex; flex-direction: column; gap: 0.35rem; }
    .label { font-size: 0.85rem; color: var(--muted); }
    .value { font-size: 1.5rem; font-weight: 700; }
    .savings { color: var(--success, #16a34a); }
    .danger { color: var(--danger, #dc2626); }
    .section-gap { margin-top: 1.25rem; }
    .data-table { width: 100%; border-collapse: collapse; margin-top: 0.75rem; }
    .data-table th, .data-table td { text-align: left; padding: 0.65rem 0.75rem; border-bottom: 1px solid var(--border); font-size: 0.9rem; }
    .badge { display: inline-block; padding: 0.2rem 0.55rem; border-radius: 6px; font-size: 0.8rem; background: var(--surface-alt); font-weight: 600; }
  `],
})
export class CommitmentsComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);

  readonly selectedProvider = signal<string>('ALL');
  readonly report = signal<CommitmentUtilizationReport | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.loadReport();
  }

  onProviderChange(provider: string): void {
    this.selectedProvider.set(provider);
    this.loadReport();
  }

  private loadReport(): void {
    this.error.set(null);
    this.api.getCommitmentUtilization(this.selectedProvider()).subscribe({
      next: (data) => this.report.set(data),
      error: () => this.error.set('Failed to load commitment utilization report.'),
    });
  }
}
