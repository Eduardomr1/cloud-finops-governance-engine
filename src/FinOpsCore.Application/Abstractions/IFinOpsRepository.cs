using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Application.Abstractions;

public interface IFinOpsRepository
{
    Task<ImportBatch?> GetImportBatchByKeyAsync(string idempotencyKey, CancellationToken ct);
    Task<CostCenter> GetOrCreateCostCenterAsync(string code, string name, CancellationToken ct);
    Task<CloudAccount> GetOrCreateCloudAccountAsync(string provider, string externalAccountId, string accountName, Guid costCenterId, CancellationToken ct);
    Task AddImportBatchAsync(ImportBatch batch, IReadOnlyList<CostLineItem> lineItems, CancellationToken ct);
    Task AddRecommendationsIfNewAsync(IReadOnlyList<OptimizationRecommendation> recommendations, CancellationToken ct);
    Task<IReadOnlyList<RecommendationDto>> GetRecommendationsAsync(string? provider, string? status, CancellationToken ct);
    Task<OptimizationRecommendation?> GetRecommendationByIdAsync(Guid id, CancellationToken ct);
    Task<Budget> UpsertBudgetAsync(Guid costCenterId, int year, int month, decimal monthlyLimitUsd, decimal warningPct, decimal breachPct, CancellationToken ct);
    Task<IReadOnlyList<(Budget Budget, CostCenter CostCenter, decimal ActualSpend)>> GetBudgetsWithSpendAsync(int? year, int? month, CancellationToken ct);
    Task AddBudgetAlertsIfNewAsync(IReadOnlyList<BudgetAlert> alerts, CancellationToken ct);
    Task<IReadOnlyList<BudgetAlertDto>> GetBudgetAlertsAsync(CancellationToken ct);
    Task<IReadOnlyDictionary<string, decimal>> GetExchangeRatesToUsdAsync(CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface ICostAnalyticsQueryService
{
    Task<CostSummaryDto> GetCostSummaryAsync(string? provider, string? costCenterCode, CancellationToken ct);
    Task<IReadOnlyList<CostLineItem>> GetCostLineItemsForExportAsync(string? provider, string? costCenterCode, CancellationToken ct);
}

public interface IFinOpsMetrics
{
    void RecordBillingImport(string provider, int recordCount, decimal billedCost);
    void RecordRecommendationApplied(string category, decimal monthlySavingsUsd);
    void RecordBudgetAlert(string severity);
}
