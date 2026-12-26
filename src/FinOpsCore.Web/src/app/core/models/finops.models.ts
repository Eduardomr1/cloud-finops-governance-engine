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

export interface SavingsSummary {
  pendingMonthlyUsd: number;
  realizedMonthlyUsd: number;
  realizedAnnualUsd: number;
  pendingCount: number;
  appliedCount: number;
  dismissedCount: number;
  captureRatePct: number;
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

export interface SpendForecast {
  year: number;
  month: number;
  provider?: string | null;
  monthToDateSpendUsd: number;
  elapsedDays: number;
  totalDaysInMonth: number;
  dailyRunRateUsd: number;
  projectedMonthEndSpendUsd: number;
  remainingProjectedSpendUsd: number;
}

export interface SpendAnomaly {
  date: string;
  provider: string;
  serviceName: string;
  actualSpendUsd: number;
  meanUsd: number;
  stdDevUsd: number;
  zScore: number;
  severity: string;
}

export interface CostLineItem {
  id: string;
  importBatchId: string;
  cloudAccountId: string;
  costCenterId: string;
  billingPeriodStart: string;
  billingPeriodEnd: string;
  provider: string;
  serviceName: string;
  serviceCategory: string;
  resourceId: string;
  resourceName: string;
  resourceType: string;
  region: string;
  usageQuantity: number;
  usageUnit: string;
  billedCost: number;
  effectiveCost: number;
  currency: string;
  avgCpuUtilizationPct?: number | null;
  isAttached: boolean;
  createdAtUtc: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CostCenterEfficiency {
  costCenterCode: string;
  costCenterName: string;
  totalEffectiveSpendUsd: number;
  pendingWasteUsd: number;
  wasteRatioPct: number;
  budgetUtilizationPct: number;
  efficiencyGrade: 'A' | 'B' | 'C' | 'D' | string;
}

export interface CommitmentBreakdownItem {
  provider: string;
  serviceCategory: string;
  costCenterCode: string;
  costCenterName: string;
  eligibleEffectiveSpendUsd: number;
  committedSpendUsd: number;
  onDemandSpendUsd: number;
  committedCapacityUsd: number;
  unusedCommitmentUsd: number;
  realizedDiscountUsd: number;
  coveragePct: number;
  utilizationPct: number;
  recommendedAction: 'ReallocateCommitment' | 'PurchaseSavingsPlan' | 'Optimal' | string;
  estimatedMonthlySavingsOpportunityUsd: number;
}

export interface CommitmentReallocationRecommendation {
  provider: string;
  serviceCategory: string;
  sourceCostCenterCode: string;
  targetCostCenterCode: string;
  reallocatableMonthlyUsd: number;
  actionSummary: string;
}

export interface CommitmentUtilizationReport {
  totalEligibleEffectiveSpendUsd: number;
  committedSpendUsd: number;
  onDemandSpendUsd: number;
  totalCommittedCapacityUsd: number;
  totalCommitmentWasteUsd: number;
  totalRealizedDiscountUsd: number;
  overallCoveragePct: number;
  overallUtilizationPct: number;
  breakdown: CommitmentBreakdownItem[];
  reallocationRecommendations: CommitmentReallocationRecommendation[];
}
