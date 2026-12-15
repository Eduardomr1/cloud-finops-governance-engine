import { CommonModule, CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BillingImportResult } from '../../core/models/finops.models';
import { FinOpsApiService } from '../../core/services/finops-api.service';
import { ToastService } from '../../core/services/toast.service';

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

        <div
          class="dropzone"
          [class.dropzone-active]="isDragging()"
          (dragover)="onDragOver($event)"
          (dragleave)="onDragLeave($event)"
          (drop)="onDrop($event)"
        >
          <p class="dropzone-title">
            Drag &amp; drop a FOCUS <code>.csv</code> file here, or
            <label class="file-browse" for="focus-csv-file">browse</label>
          </p>
          <input
            id="focus-csv-file"
            type="file"
            accept=".csv,text/csv"
            class="file-input"
            (change)="onFileSelected($event)"
          />
          @if (selectedFileName(); as fileName) {
            <p class="dropzone-meta">Loaded file: <strong>{{ fileName }}</strong></p>
          }
          @if (fileError(); as err) {
            <p class="dropzone-error">{{ err }}</p>
          }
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
    .dropzone {
      border: 2px dashed var(--border);
      border-radius: 10px;
      padding: 1.15rem;
      text-align: center;
      background: rgba(30, 41, 59, 0.45);
      transition: border-color 0.15s ease, background 0.15s ease;
    }
    .dropzone-active {
      border-color: var(--accent);
      background: rgba(56, 189, 248, 0.1);
    }
    .dropzone-title { margin: 0; font-size: 0.92rem; color: var(--text); }
    .dropzone-meta { margin: 0.45rem 0 0; font-size: 0.82rem; color: var(--success); }
    .dropzone-error { margin: 0.45rem 0 0; font-size: 0.82rem; color: var(--danger); }
    .file-browse {
      color: var(--accent);
      text-decoration: underline;
      cursor: pointer;
      font-weight: 600;
    }
    .file-input {
      position: absolute;
      width: 1px;
      height: 1px;
      padding: 0;
      margin: -1px;
      overflow: hidden;
      clip: rect(0, 0, 0, 0);
      border: 0;
    }
    .result-card { margin-top: 1rem; border-color: var(--success); }
  `],
})
export class ImportComponent {
  private readonly api = inject(FinOpsApiService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly loading = signal(false);
  readonly result = signal<BillingImportResult | null>(null);
  readonly isDragging = signal(false);
  readonly selectedFileName = signal<string | null>(null);
  readonly fileError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    idempotencyKey: [`focus-${Date.now()}`, Validators.required],
    focusCsvContent: ['', Validators.required],
  });

  loadSample(): void {
    this.fileError.set(null);
    this.selectedFileName.set(null);
    this.form.patchValue({ focusCsvContent: SAMPLE_FOCUS_CSV });
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(true);
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(false);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragging.set(false);

    const file = event.dataTransfer?.files?.[0];
    if (file) {
      this.handleFile(file);
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0];
    if (file) {
      this.handleFile(file);
    }
    if (input) {
      input.value = '';
    }
  }

  handleFile(file: File): void {
    const isCsv =
      file.name.toLowerCase().endsWith('.csv') ||
      file.type === 'text/csv' ||
      file.type === 'application/vnd.ms-excel';

    if (!isCsv) {
      const msg = 'Only .csv FOCUS billing files are supported.';
      this.fileError.set(msg);
      this.toast.showError('Invalid file type', msg);
      return;
    }

    this.fileError.set(null);
    this.selectedFileName.set(file.name);

    const reader = new FileReader();
    reader.onload = () => {
      const content = typeof reader.result === 'string' ? reader.result : '';
      this.form.patchValue({ focusCsvContent: content });
      this.toast.showSuccess('CSV loaded', `${file.name} is ready for import.`);
    };
    reader.onerror = () => {
      const msg = `Could not read ${file.name}.`;
      this.fileError.set(msg);
      this.toast.showError('File read failed', msg);
    };
    reader.readAsText(file);
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.api.importBilling(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.result.set(res);
        this.loading.set(false);
        this.toast.showSuccess(
          res.wasDuplicate ? 'Import replayed (idempotent)' : 'Billing import completed',
          `${res.recordsImported} record(s) processed, ${res.recommendationsGenerated} recommendation(s) generated.`,
        );
      },
      error: () => this.loading.set(false),
    });
  }
}
