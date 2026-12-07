import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CostSummary } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DecimalPipe],
  template: `
    <div class="header-row">
      <div>
        <h1>Multi-Cloud FinOps Overview</h1>
        <p class="muted">Real-time normalized FOCUS spend across AWS, Azure, and GCP.</p>
      </div>
      <div class="filters">
        <select [ngModel]="selectedProvider()" (ngModelChange)="onProviderChange($event)" aria-label="Provider filter">
          <option value="ALL">All Providers</option>
          <option value="AWS">AWS</option>
          <option value="Azure">Azure</option>
          <option value="GCP">GCP</option>
        </select>
        <select [ngModel]="selectedCostCenter()" (ngModelChange)="onCostCenterChange($event)" aria-label="Cost Center filter">
          <option value="ALL">All Cost Centers</option>
          @for (cc of costCenters(); track cc) {
            <option [value]="cc">{{ cc }}</option>
          }
        </select>
        <a class="btn" [href]="exportUrl()" target="_blank" rel="noopener">Export CSV</a>
      </div>
    </div>

    @if (error()) {
      <div class="card error">{{ error() }}</div>
    }

    @if (summary(); as s) {
      <section class="kpi-grid">
        <div class="card kpi">
          <span class="label">Total Effective Spend</span>
          <strong class="value">{{ s.totalEffectiveCost | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi">
          <span class="label">Total Billed Cost</span>
          <strong class="value">{{ s.totalBilledCost | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi">
          <span class="label">Potential Monthly Savings</span>
          <strong class="value savings">{{ s.potentialMonthlySavingsUsd | currency:'USD':'symbol':'1.2-2' }}</strong>
        </div>
        <div class="card kpi">
          <span class="label">Active Budget Alerts</span>
          <strong class="value" [class.danger]="s.activeAlertsCount > 0">{{ s.activeAlertsCount }}</strong>
        </div>
      </section>

      <section class="two-col">
        <div class="card">
          <h2>Spend by Cloud Provider</h2>
          @for (p of s.byProvider; track p.provider) {
            <div class="bar-row">
              <div class="bar-label">
                <span class="badge" [ngClass]="'badge-' + p.provider.toLowerCase()">{{ p.provider }}</span>
                <span>{{ p.effectiveCost | currency:'USD' }} ({{ p.sharePct | number:'1.1-1' }}%)</span>
              </div>
              <div class="bar-track">
                <div class="bar-fill" [style.width.%]="p.sharePct"></div>
              </div>
            </div>
          } @empty {
            <p class="muted">No billing records match the selected filters.</p>
          }
        </div>

        <div class="card">
          <h2>Top Cloud Services</h2>
          <table>
            <thead>
              <tr><th>Provider</th><th>Service</th><th>Resources</th><th>Effective Cost</th></tr>
            </thead>
            <tbody>
              @for (svc of s.topServices; track svc.provider + svc.serviceName) {
                <tr>
                  <td><span class="badge" [ngClass]="'badge-' + svc.provider.toLowerCase()">{{ svc.provider }}</span></td>
                  <td>{{ svc.serviceName }}</td>
                  <td>{{ svc.resourceCount }}</td>
                  <td>{{ svc.effectiveCost | currency:'USD' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    }
  `,
  styles: [`
    .header-row { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 1rem; margin-bottom: 1.5rem; }
    h1 { margin: 0; font-size: 1.5rem; }
    h2 { margin-top: 0; font-size: 1.1rem; }
    .muted { color: var(--muted); margin: 0.25rem 0 0; }
    .filters { display: flex; gap: 0.6rem; flex-wrap: wrap; align-items: center; }
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 1.5rem; }
    .kpi { display: flex; flex-direction: column; gap: 0.4rem; }
    .label { color: var(--muted); font-size: 0.82rem; text-transform: uppercase; }
    .value { font-size: 1.6rem; }
    .savings { color: var(--success); }
    .danger { color: var(--danger); }
    .two-col { display: grid; grid-template-columns: repeat(auto-fit, minmax(360px, 1fr)); gap: 1rem; }
    .bar-row { margin-bottom: 0.9rem; }
    .bar-label { display: flex; justify-content: space-between; margin-bottom: 0.35rem; font-size: 0.9rem; }
    .bar-track { height: 10px; background: var(--surface-alt); border-radius: 999px; overflow: hidden; }
    .bar-fill { height: 100%; background: var(--accent); border-radius: 999px; }
    .error { border-color: var(--danger); color: #fca5a5; margin-bottom: 1rem; }
  `],
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);

  readonly summary = signal<CostSummary | null>(null);
  readonly selectedProvider = signal<string>('ALL');
  readonly selectedCostCenter = signal<string>('ALL');
  readonly error = signal<string | null>(null);

  readonly costCenters = computed(() =>
    (this.summary()?.byCostCenter ?? []).map((c) => c.costCenterCode)
  );

  readonly exportUrl = computed(() =>
    this.api.getCostExportUrl(this.selectedProvider(), this.selectedCostCenter())
  );

  ngOnInit(): void {
    this.loadSummary();
  }

  onProviderChange(provider: string): void {
    this.selectedProvider.set(provider);
    this.loadSummary();
  }

  onCostCenterChange(code: string): void {
    this.selectedCostCenter.set(code);
    this.loadSummary();
  }

  loadSummary(): void {
    this.error.set(null);
    this.api.getCostSummary(this.selectedProvider(), this.selectedCostCenter()).subscribe({
      next: (data) => this.summary.set(data),
      error: () => this.error.set('Unable to load FinOps cost summary from API.'),
    });
  }
}
