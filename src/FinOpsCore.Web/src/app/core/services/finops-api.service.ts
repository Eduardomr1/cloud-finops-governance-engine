import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  BillingImportRequest,
  BillingImportResult,
  BudgetsOverview,
  BudgetAlert,
  BudgetStatus,
  CommitmentUtilizationReport,
  CostCenterEfficiency,
  CostLineItem,
  CostSummary,
  CreateBudgetRequest,
  PagedResult,
  Recommendation,
  SavingsSummary,
  SpendAnomaly,
  SpendForecast,
} from '../models/finops.models';

@Injectable({ providedIn: 'root' })
export class FinOpsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  getCostSummary(provider?: string, costCenterCode?: string): Observable<CostSummary> {
    let params = new HttpParams();
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    if (costCenterCode && costCenterCode !== 'ALL') params = params.set('costCenterCode', costCenterCode);
    return this.http.get<CostSummary>(`${this.baseUrl}/costs/summary`, { params });
  }

  getCostExportUrl(provider?: string, costCenterCode?: string): string {
    const query = new URLSearchParams();
    if (provider && provider !== 'ALL') query.set('provider', provider);
    if (costCenterCode && costCenterCode !== 'ALL') query.set('costCenterCode', costCenterCode);
    const qs = query.toString();
    return qs ? `${this.baseUrl}/costs/export/csv?${qs}` : `${this.baseUrl}/costs/export/csv`;
  }

  getRecommendations(provider?: string, status?: string): Observable<Recommendation[]> {
    let params = new HttpParams();
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    if (status && status !== 'ALL') params = params.set('status', status);
    return this.http.get<Recommendation[]>(`${this.baseUrl}/recommendations`, { params });
  }

  getSavingsSummary(): Observable<SavingsSummary> {
    return this.http.get<SavingsSummary>(`${this.baseUrl}/recommendations/savings-summary`);
  }

  applyRecommendation(id: string, appliedBy: string): Observable<Recommendation> {
    return this.http.post<Recommendation>(`${this.baseUrl}/recommendations/${id}/apply`, { appliedBy });
  }

  getForecast(provider?: string): Observable<SpendForecast> {
    let params = new HttpParams();
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    return this.http.get<SpendForecast>(`${this.baseUrl}/costs/forecast`, { params });
  }

  getAnomalies(provider?: string): Observable<SpendAnomaly[]> {
    let params = new HttpParams();
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    return this.http.get<SpendAnomaly[]>(`${this.baseUrl}/costs/anomalies`, { params });
  }

  syncConnector(provider: string): Observable<BillingImportResult> {
    return this.http.post<BillingImportResult>(`${this.baseUrl}/connectors/sync/${provider}`, {});
  }

  dismissRecommendation(id: string, dismissedBy: string, reason?: string): Observable<Recommendation> {
    return this.http.post<Recommendation>(`${this.baseUrl}/recommendations/${id}/dismiss`, { dismissedBy, reason });
  }

  getBudgetsOverview(year?: number, month?: number): Observable<BudgetsOverview> {
    let params = new HttpParams();
    if (year) params = params.set('year', year);
    if (month) params = params.set('month', month);
    return this.http.get<BudgetsOverview>(`${this.baseUrl}/budgets`, { params });
  }

  upsertBudget(payload: CreateBudgetRequest): Observable<BudgetStatus> {
    return this.http.post<BudgetStatus>(`${this.baseUrl}/budgets`, payload);
  }

  importBilling(payload: BillingImportRequest): Observable<BillingImportResult> {
    return this.http.post<BillingImportResult>(`${this.baseUrl}/billing/import`, payload);
  }

  getLineItems(provider?: string, page = 1, pageSize = 25): Observable<PagedResult<CostLineItem>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    return this.http.get<PagedResult<CostLineItem>>(`${this.baseUrl}/costs/line-items`, { params });
  }

  acknowledgeAlert(id: string): Observable<BudgetAlert> {
    return this.http.post<BudgetAlert>(`${this.baseUrl}/budgets/alerts/${id}/acknowledge`, {});
  }

  getEfficiencyLeaderboard(): Observable<CostCenterEfficiency[]> {
    return this.http.get<CostCenterEfficiency[]>(`${this.baseUrl}/costs/efficiency-leaderboard`);
  }

  getCommitmentUtilization(provider?: string, costCenterCode?: string): Observable<CommitmentUtilizationReport> {
    let params = new HttpParams();
    if (provider && provider !== 'ALL') params = params.set('provider', provider);
    if (costCenterCode && costCenterCode !== 'ALL') params = params.set('costCenterCode', costCenterCode);
    return this.http.get<CommitmentUtilizationReport>(`${this.baseUrl}/commitments/utilization`, { params });
  }
}
