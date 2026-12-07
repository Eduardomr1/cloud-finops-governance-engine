import { CommonModule, CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BillingImportResult } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';

const SAMPLE_FOCUS_CSV = `ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
AWS,109876543210,aws-prod-core,CC-PLATFORM,Core Platform & SRE,2026-12-01,2026-12-31,Amazon EBS,Storage,vol-0abc9988,orphan-etl-vol,gp3-1TB,us-east-1,1024,GB-Month,340.00,340.00,USD,,false
GCP,gcp-data-lake-prod,gcp-ml-analytics,CC-DATA-AI,Data Engineering & ML,2026-12-01,2026-12-31,Compute Engine,Compute,vm-ml-09,ml-trainer-09,n1-standard-8,us-central1,720,Hours,920.00,880.00,USD,5.8,true`;

@Component({
  selector: 'app-import',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe],
  template: `
    <h1>FOCUS Billing Ingestion</h1>
    <p class="muted">Idempotent multi-cloud FOCUS CSV ingestion with automated idle resource detection.</p>

    <div class="card">
      <form [formGroup]="form" (ngSubmit)="submit()" class="import-form">
        <div class="row">
          <input formControlName="idempotencyKey" placeholder="Idempotency Key (e.g. focus-2026-12-batch-1)" />
          <button type="button" class="btn btn-secondary" (click)="loadSample()">Load Sample FOCUS CSV</button>
        </div>
        <textarea formControlName="focusCsvContent" rows="8" placeholder="Paste FOCUS CSV content here..."></textarea>
        <button class="btn" type="submit" [disabled]="form.invalid || loading()">
          {{ loading() ? 'Importing...' : 'Import Billing Batch' }}
        </button>
      </form>
    </div>

    @if (result(); as res) {
      <div class="card result-card">
        <h3>Import Completed {{ res.wasDuplicate ? '(Idempotent Replay)' : '' }}</h3>
        <p>
          Records: <strong>{{ res.recordsImported }}</strong> |
          Total Billed: <strong>{{ res.totalBilledCost | currency:'USD' }}</strong> |
          Recommendations Generated: <strong>{{ res.recommendationsGenerated }}</strong> |
          Alerts Triggered: <strong>{{ res.alertsTriggered }}</strong>
        </p>
      </div>
    }
  `,
  styles: [`
    h1 { margin: 0; font-size: 1.5rem; }
    .muted { color: var(--muted); margin-bottom: 1.25rem; }
    .import-form { display: flex; flex-direction: column; gap: 0.85rem; }
    .row { display: flex; gap: 0.75rem; flex-wrap: wrap; }
    .row input { flex: 1; min-width: 240px; }
    .result-card { margin-top: 1rem; border-color: var(--success); }
  `],
})
export class ImportComponent {
  private readonly api = inject(FinOpsApiService);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(false);
  readonly result = signal<BillingImportResult | null>(null);

  readonly form = this.fb.nonNullable.group({
    idempotencyKey: [`focus-${Date.now()}`, Validators.required],
    focusCsvContent: ['', Validators.required],
  });

  loadSample(): void {
    this.form.patchValue({ focusCsvContent: SAMPLE_FOCUS_CSV });
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.api.importBilling(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.result.set(res);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }
}
