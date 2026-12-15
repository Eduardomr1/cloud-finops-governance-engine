import { CommonModule, CurrencyPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Recommendation } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-recommendations',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe],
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
    .savings { color: var(--success); font-weight: 600; }
  `],
})
export class RecommendationsComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);
  private readonly toast = inject(ToastService);

  readonly recommendations = signal<Recommendation[]>([]);
  readonly providerFilter = signal<string>('ALL');
  readonly statusFilter = signal<string>('ALL');

  readonly totalPendingMonthly = computed(() =>
    this.recommendations()
      .filter((r) => r.status === 'Pending')
      .reduce((acc, r) => acc + r.estimatedMonthlySavingsUsd, 0)
  );

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getRecommendations(this.providerFilter(), this.statusFilter()).subscribe({
      next: (items) => this.recommendations.set(items),
    });
  }

  apply(rec: Recommendation): void {
    this.api.applyRecommendation(rec.id, 'finops-lead@finopscore.io').subscribe({
      next: (updated) => {
        this.recommendations.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
        this.toast.showSuccess('Recommendation applied', updated.title);
      },
    });
  }

  dismiss(rec: Recommendation): void {
    this.api.dismissRecommendation(rec.id, 'finops-lead@finopscore.io').subscribe({
      next: (updated) => {
        this.recommendations.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
        this.toast.showSuccess('Recommendation dismissed', updated.title);
      },
    });
  }
}
