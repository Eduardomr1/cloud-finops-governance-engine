import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CostCenterEfficiency, CostSummary, SpendAnomaly, SpendForecast } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { ToastService } from '../../core/services/toast.service';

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

    <div class="card sync-row">
      <strong>Sync Cloud Connector</strong>
      @for (p of connectorProviders; track p) {
        <button class="btn" type="button" [disabled]="syncing() !== null" (click)="syncConnector(p)">
          {{ syncing() === p ? 'Syncing ' + p + '...' : p }}
        </button>
      }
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

      <section class="two-col section-gap">
        @if (forecast(); as f) {
          <div class="card forecast">
            <h2>Monthly Spend Forecast</h2>
            <div class="forecast-grid">
              <div class="kpi">
                <span class="label">Month-to-Date Spend</span>
                <strong class="value" data-testid="mtd">{{ f.monthToDateSpendUsd | currency:'USD' }}</strong>
              </div>
              <div class="kpi">
                <span class="label">Projected End-of-Month Spend</span>
                <strong class="value" data-testid="projected">{{ f.projectedMonthEndSpendUsd | currency:'USD' }}</strong>
              </div>
              <div class="kpi">
                <span class="label">Daily Burn Rate</span>
                <strong class="value" data-testid="burn">{{ f.dailyRunRateUsd | currency:'USD' }}</strong>
              </div>
            </div>
            <p class="muted">Day {{ f.elapsedDays }} of {{ f.totalDaysInMonth }}</p>
          </div>
        }
        <div class="card">
          <h2>Spend Anomalies</h2>
          <table>
            <thead>
              <tr><th>Date</th><th>Provider</th><th>Service</th><th>Z-Score</th><th>Severity</th></tr>
            </thead>
            <tbody>
              @for (a of anomalies(); track a.date + a.provider + a.serviceName) {
                <tr>
                  <td>{{ a.date }}</td>
                  <td><span class="badge" [ngClass]="'badge-' + a.provider.toLowerCase()">{{ a.provider }}</span></td>
                  <td>{{ a.serviceName }}</td>
                  <td>{{ a.zScore | number:'1.2-2' }}</td>
                  <td><span class="badge" [ngClass]="a.severity === 'Critical' || a.severity === 'High' ? 'badge-breach' : 'badge-warning'">{{ a.severity }}</span></td>
                </tr>
              } @empty {
                <tr><td colspan="5" class="muted">No spend anomalies detected.</td></tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="two-col section-gap">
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

      <section class="card" data-testid="efficiency-leaderboard">
        <h2>Cost Center Efficiency Leaderboard</h2>
        <table>
          <thead>
            <tr>
              <th>Cost Center</th>
              <th>Effective Spend</th>
              <th>Pending Waste</th>
              <th>Waste Ratio</th>
              <th>Budget Utilization</th>
              <th>Grade</th>
            </tr>
          </thead>
          <tbody>
            @for (entry of efficiencyLeaderboard(); track entry.costCenterCode) {
              <tr>
                <td>
                  <strong>{{ entry.costCenterCode }}</strong>
                  <span class="muted"> — {{ entry.costCenterName }}</span>
                </td>
                <td>{{ entry.totalEffectiveSpendUsd | currency:'USD' }}</td>
                <td>{{ entry.pendingWasteUsd | currency:'USD' }}</td>
                <td>{{ entry.wasteRatioPct | number:'1.1-1' }}%</td>
                <td>{{ entry.budgetUtilizationPct | number:'1.1-1' }}%</td>
                <td>
                  <span class="badge" [ngClass]="gradeBadgeClass(entry.efficiencyGrade)">{{ entry.efficiencyGrade }}</span>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="muted">No cost center efficiency data available.</td></tr>
            }
          </tbody>
        </table>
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
    .sync-row { display: flex; gap: 0.6rem; align-items: center; flex-wrap: wrap; margin-bottom: 1.5rem; }
    .section-gap { margin-bottom: 1rem; }
    .forecast-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 1rem; }
    .error { border-color: var(--danger); color: #fca5a5; margin-bottom: 1rem; }
    .badge-grade-a { background: rgba(34, 197, 94, 0.16); color: #4ade80; }
    .badge-grade-b { background: rgba(56, 189, 248, 0.16); color: #38bdf8; }
    .badge-grade-c { background: rgba(245, 158, 11, 0.16); color: #fbbf24; }
    .badge-grade-d { background: rgba(239, 68, 68, 0.16); color: #f87171; }
  `],
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);
  private readonly toast = inject(ToastService);

  readonly connectorProviders = ['AWS', 'Azure', 'GCP'] as const;
  readonly forecast = signal<SpendForecast | null>(null);
  readonly anomalies = signal<SpendAnomaly[]>([]);
  readonly efficiencyLeaderboard = signal<CostCenterEfficiency[]>([]);
  readonly syncing = signal<string | null>(null);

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
    this.api.getForecast(this.selectedProvider()).subscribe({
      next: (data) => this.forecast.set(data),
      error: () => this.forecast.set(null),
    });
    this.api.getAnomalies(this.selectedProvider()).subscribe({
      next: (data) => this.anomalies.set(data),
      error: () => this.anomalies.set([]),
    });
    this.api.getEfficiencyLeaderboard().subscribe({
      next: (data) => this.efficiencyLeaderboard.set(data),
      error: () => this.efficiencyLeaderboard.set([]),
    });
  }

  gradeBadgeClass(grade: string): string {
    switch (grade.toUpperCase()) {
      case 'A':
        return 'badge-grade-a';
      case 'B':
        return 'badge-grade-b';
      case 'C':
        return 'badge-grade-c';
      default:
        return 'badge-grade-d';
    }
  }

  syncConnector(provider: string): void {
    this.syncing.set(provider);
    this.api.syncConnector(provider).subscribe({
      next: (result) => {
        this.syncing.set(null);
        this.toast.showSuccess(`${provider} connector synced`, `${result.recordsImported} records imported.`);
        this.loadSummary();
      },
      error: () => this.syncing.set(null),
    });
  }
}
