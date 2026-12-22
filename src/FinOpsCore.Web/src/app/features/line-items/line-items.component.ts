import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CostLineItem, PagedResult } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';

@Component({
  selector: 'app-line-items',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DecimalPipe],
  template: `
    <div class="header-row">
      <div>
        <h1>FOCUS Cost Line Items Explorer</h1>
        <p class="muted">
          Showing {{ pagedResult()?.items?.length ?? 0 }} of {{ pagedResult()?.totalCount ?? 0 }} normalized billing records
        </p>
      </div>
      <div class="filters">
        <select
          aria-label="Provider filter"
          [ngModel]="providerFilter()"
          (ngModelChange)="onProviderChange($event)">
          <option value="ALL">All Providers</option>
          <option value="AWS">AWS</option>
          <option value="Azure">Azure</option>
          <option value="GCP">GCP</option>
        </select>
        <select
          aria-label="Page size"
          [ngModel]="pageSize()"
          (ngModelChange)="onPageSizeChange($event)">
          <option [ngValue]="10">10 / page</option>
          <option [ngValue]="25">25 / page</option>
          <option [ngValue]="50">50 / page</option>
        </select>
      </div>
    </div>

    <div class="card">
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Provider</th>
              <th>Billing Period</th>
              <th>Service</th>
              <th>Resource</th>
              <th>Usage</th>
              <th>CPU &amp; Attachment</th>
              <th>Billed Cost</th>
              <th>Effective Cost</th>
            </tr>
          </thead>
          <tbody>
            @for (item of pagedResult()?.items ?? []; track item.id) {
              <tr>
                <td>
                  <span class="badge" [ngClass]="'badge-' + item.provider.toLowerCase()">
                    {{ item.provider }}
                  </span>
                </td>
                <td>
                  <div>{{ item.billingPeriodStart }}</div>
                  <small class="muted">to {{ item.billingPeriodEnd }}</small>
                </td>
                <td>
                  <div><strong>{{ item.serviceName }}</strong></div>
                  <small class="muted">{{ item.serviceCategory }}</small>
                </td>
                <td>
                  <div>{{ item.resourceName }}</div>
                  <small class="muted">{{ item.resourceType }} &middot; {{ item.region }}</small>
                </td>
                <td>{{ item.usageQuantity | number:'1.0-2' }} {{ item.usageUnit }}</td>
                <td>
                  <div class="badge-group">
                    @if (item.avgCpuUtilizationPct !== null && item.avgCpuUtilizationPct !== undefined) {
                      <span
                        class="badge"
                        [ngClass]="item.avgCpuUtilizationPct < 10 ? 'badge-warning' : 'badge-healthy'">
                        CPU {{ item.avgCpuUtilizationPct | number:'1.0-1' }}%
                      </span>
                    } @else {
                      <span class="badge badge-muted">CPU N/A</span>
                    }
                    <span class="badge" [ngClass]="item.isAttached ? 'badge-healthy' : 'badge-breach'">
                      {{ item.isAttached ? 'Attached' : 'Unattached' }}
                    </span>
                  </div>
                </td>
                <td>{{ item.billedCost | currency:item.currency }}</td>
                <td><strong>{{ item.effectiveCost | currency:'USD' }}</strong></td>
              </tr>
            } @empty {
              <tr>
                <td colspan="8" class="muted">No cost line items found for the selected filter.</td>
              </tr>
            }
          </tbody>
        </table>
      </div>

      <div class="pagination">
        <span class="muted">
          Page {{ pagedResult()?.page ?? page() }} of {{ totalPages() }}
        </span>
        <div class="pagination-actions">
          <button
            class="btn btn-secondary"
            type="button"
            (click)="previousPage()"
            [disabled]="page() <= 1">
            Previous
          </button>
          <button
            class="btn btn-secondary"
            type="button"
            (click)="nextPage()"
            [disabled]="page() >= totalPages()">
            Next
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .header-row { display: flex; justify-content: space-between; align-items: center; gap: 1rem; margin-bottom: 1.25rem; flex-wrap: wrap; }
    h1 { margin: 0; font-size: 1.5rem; }
    .muted { color: var(--muted); }
    .filters { display: flex; gap: 0.6rem; flex-wrap: wrap; }
    .table-wrap { overflow-x: auto; }
    .badge-group { display: flex; gap: 0.4rem; flex-wrap: wrap; }
    .badge-muted { background: rgba(148, 163, 184, 0.16); color: var(--muted); }
    .pagination {
      display: flex; justify-content: space-between; align-items: center;
      margin-top: 1rem; padding-top: 0.75rem; border-top: 1px solid var(--border);
    }
    .pagination-actions { display: flex; gap: 0.5rem; }
  `],
})
export class LineItemsComponent implements OnInit {
  private readonly api = inject(FinOpsApiService);

  readonly page = signal<number>(1);
  readonly pageSize = signal<number>(25);
  readonly providerFilter = signal<string>('ALL');
  readonly pagedResult = signal<PagedResult<CostLineItem> | null>(null);

  ngOnInit(): void {
    this.load();
  }

  totalPages(): number {
    return Math.max(1, this.pagedResult()?.totalPages ?? 1);
  }

  load(): void {
    this.api.getLineItems(this.providerFilter(), this.page(), this.pageSize()).subscribe({
      next: (result) => this.pagedResult.set(result),
    });
  }

  onProviderChange(provider: string): void {
    this.providerFilter.set(provider);
    this.page.set(1);
    this.load();
  }

  onPageSizeChange(size: number): void {
    this.pageSize.set(Number(size));
    this.page.set(1);
    this.load();
  }

  previousPage(): void {
    if (this.page() <= 1) return;
    this.page.update((p) => p - 1);
    this.load();
  }

  nextPage(): void {
    if (this.page() >= this.totalPages()) return;
    this.page.update((p) => p + 1);
    this.load();
  }
}
