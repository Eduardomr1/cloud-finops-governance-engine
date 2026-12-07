export type CloudProvider = 'AWS' | 'Azure' | 'GCP';

export interface ProviderSpend {
  provider: string;
  billedCost: number;
  effectiveCost: number;
  sharePct: number;
}

export interface ServiceSpend {
  provider: string;
  serviceName: string;
  effectiveCost: number;
  resourceCount: number;
}

export interface CostCenterSpend {
  costCenterId: string;
  costCenterCode: string;
  costCenterName: string;
  effectiveCost: number;
}

export interface CostSummary {
  totalBilledCost: number;
  totalEffectiveCost: number;
  potentialMonthlySavingsUsd: number;
  activeAlertsCount: number;
  byProvider: ProviderSpend[];
  topServices: ServiceSpend[];
  byCostCenter: CostCenterSpend[];
}

export interface Recommendation {
  id: string;
  provider: string;
  costCenterCode: string;
  resourceId: string;
  resourceName: string;
  resourceType: string;
  category: string;
  title: string;
  rationale: string;
  estimatedMonthlySavingsUsd: number;
  estimatedAnnualSavingsUsd: number;
  status: 'Pending' | 'Applied' | 'Dismissed';
  appliedBy?: string | null;
  appliedAtUtc?: string | null;
}

export interface BudgetStatus {
  budgetId: string;
  costCenterId: string;
  costCenterCode: string;
  costCenterName: string;
  periodYear: number;
  periodMonth: number;
  monthlyLimitUsd: number;
  actualSpendUsd: number;
  utilizationPct: number;
  governanceStatus: 'Healthy' | 'Warning' | 'Breach';
}

export interface BudgetAlert {
  id: string;
  costCenterId: string;
  costCenterCode: string;
  severity: 'Warning' | 'Breach';
  consumedAmountUsd: number;
  budgetLimitUsd: number;
  utilizationPct: number;
  message: string;
  isAcknowledged: boolean;
  triggeredAtUtc: string;
}

export interface BudgetsOverview {
  budgets: BudgetStatus[];
  alerts: BudgetAlert[];
}

export interface CreateBudgetRequest {
  costCenterCode: string;
  costCenterName?: string;
  periodYear: number;
  periodMonth: number;
  monthlyLimitUsd: number;
  warningThresholdPct: number;
  breachThresholdPct: number;
}

export interface BillingImportRequest {
  idempotencyKey: string;
  focusCsvContent?: string;
}

export interface BillingImportResult {
  importBatchId: string;
  idempotencyKey: string;
  wasDuplicate: boolean;
  recordsImported: number;
  totalBilledCost: number;
  recommendationsGenerated: number;
  alertsTriggered: number;
}
