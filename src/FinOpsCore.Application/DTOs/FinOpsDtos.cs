namespace FinOpsCore.Application.DTOs;

public sealed record FocusBillingRecordInput(
    string Provider,
    string ExternalAccountId,
    string AccountName,
    string CostCenterCode,
    string CostCenterName,
    DateOnly BillingPeriodStart,
    DateOnly BillingPeriodEnd,
    string ServiceName,
    string ServiceCategory,
    string ResourceId,
    string ResourceName,
    string ResourceType,
    string Region,
    decimal UsageQuantity,
    string UsageUnit,
    decimal BilledCost,
    decimal EffectiveCost,
    string Currency = "USD",
    decimal? AvgCpuUtilizationPct = null,
    bool IsAttached = true);

public sealed record BillingImportRequest(
    string IdempotencyKey,
    string? FocusCsvContent,
    IReadOnlyList<FocusBillingRecordInput>? Records);

public sealed record BillingImportResult(
    Guid ImportBatchId,
    string IdempotencyKey,
    bool WasDuplicate,
    int RecordsImported,
    decimal TotalBilledCost,
    int RecommendationsGenerated,
    int AlertsTriggered);

public sealed record ProviderSpendDto(string Provider, decimal BilledCost, decimal EffectiveCost, decimal SharePct);
public sealed record ServiceSpendDto(string Provider, string ServiceName, decimal EffectiveCost, int ResourceCount);
public sealed record CostCenterSpendDto(Guid CostCenterId, string CostCenterCode, string CostCenterName, decimal EffectiveCost);

public sealed record CostSummaryDto(
    decimal TotalBilledCost,
    decimal TotalEffectiveCost,
    decimal PotentialMonthlySavingsUsd,
    int ActiveAlertsCount,
    IReadOnlyList<ProviderSpendDto> ByProvider,
    IReadOnlyList<ServiceSpendDto> TopServices,
    IReadOnlyList<CostCenterSpendDto> ByCostCenter);

public sealed record RecommendationDto(
    Guid Id,
    string Provider,
    string CostCenterCode,
    string ResourceId,
    string ResourceName,
    string ResourceType,
    string Category,
    string Title,
    string Rationale,
    decimal EstimatedMonthlySavingsUsd,
    decimal EstimatedAnnualSavingsUsd,
    string Status,
    string? AppliedBy,
    DateTime? AppliedAtUtc);

public sealed record ApplyRecommendationRequest(string AppliedBy);

public sealed record BudgetStatusDto(
    Guid BudgetId,
    Guid CostCenterId,
    string CostCenterCode,
    string CostCenterName,
    int PeriodYear,
    int PeriodMonth,
    decimal MonthlyLimitUsd,
    decimal ActualSpendUsd,
    decimal UtilizationPct,
    string GovernanceStatus);

public sealed record BudgetAlertDto(
    Guid Id,
    Guid CostCenterId,
    string CostCenterCode,
    string Severity,
    decimal ConsumedAmountUsd,
    decimal BudgetLimitUsd,
    decimal UtilizationPct,
    string Message,
    bool IsAcknowledged,
    DateTime TriggeredAtUtc);

public sealed record BudgetsOverviewDto(
    IReadOnlyList<BudgetStatusDto> Budgets,
    IReadOnlyList<BudgetAlertDto> Alerts);

public sealed record CreateBudgetRequest(
    string CostCenterCode,
    string? CostCenterName,
    int PeriodYear,
    int PeriodMonth,
    decimal MonthlyLimitUsd,
    decimal WarningThresholdPct = 80m,
    decimal BreachThresholdPct = 100m);
