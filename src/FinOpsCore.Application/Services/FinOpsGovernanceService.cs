using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.Application.Services;

public sealed class FinOpsGovernanceService(
    IFinOpsRepository repository,
    ICostAnalyticsQueryService queryService,
    FocusCsvParser csvParser,
    CsvExportService csvExporter,
    IdleResourceAnalyzer idleAnalyzer,
    BudgetGovernanceService budgetGovernance,
    CurrencyConverter currencyConverter,
    IFinOpsMetrics metrics)
{
    public async Task<BillingImportResult> ImportBillingAsync(BillingImportRequest request, CancellationToken ct)
    {
        var existingBatch = await repository.GetImportBatchByKeyAsync(request.IdempotencyKey, ct);
        if (existingBatch is not null)
            return DuplicateResult(existingBatch);

        var records = !string.IsNullOrWhiteSpace(request.FocusCsvContent)
            ? csvParser.Parse(request.FocusCsvContent)
            : (request.Records ?? []);

        var sourceFormat = string.IsNullOrWhiteSpace(request.FocusCsvContent) ? "FOCUS_JSON" : "FOCUS_CSV";
        return await IngestRecordsAsync(request.IdempotencyKey, sourceFormat, ToAsyncEnumerable(records), ct);
    }

    public async Task<BillingImportResult> ImportBillingStreamAsync(string idempotencyKey, Stream csvStream, CancellationToken ct)
    {
        var existingBatch = await repository.GetImportBatchByKeyAsync(idempotencyKey, ct);
        if (existingBatch is not null)
            return DuplicateResult(existingBatch);

        return await IngestRecordsAsync(idempotencyKey, "FOCUS_CSV", csvParser.ParseStreamAsync(csvStream, ct), ct);
    }

    private async Task<BillingImportResult> IngestRecordsAsync(
        string idempotencyKey,
        string sourceFormat,
        IAsyncEnumerable<FocusBillingRecordInput> records,
        CancellationToken ct)
    {
        var batchId = Guid.NewGuid();
        var lineItems = new List<CostLineItem>();
        var costCenterCache = new Dictionary<string, CostCenter>(StringComparer.OrdinalIgnoreCase);
        var accountCache = new Dictionary<(string Provider, string ExternalId), CloudAccount>();
        var exchangeRates = await repository.GetExchangeRatesToUsdAsync(ct);

        await foreach (var rec in records.WithCancellation(ct))
        {
            if (!CloudProviderExtensions.TryParseCanonical(rec.Provider, out var canonicalProvider))
                throw new InvalidOperationException($"Unsupported cloud provider '{rec.Provider}'. Allowed values: AWS, Azure, GCP.");

            var providerName = canonicalProvider.ToCanonicalName();
            var ccKey = rec.CostCenterCode.Trim().ToUpperInvariant();
            if (!costCenterCache.TryGetValue(ccKey, out var costCenter))
            {
                costCenter = await repository.GetOrCreateCostCenterAsync(rec.CostCenterCode, rec.CostCenterName, ct);
                costCenterCache[ccKey] = costCenter;
            }

            var accKey = (providerName, rec.ExternalAccountId.Trim());
            if (!accountCache.TryGetValue(accKey, out var account))
            {
                account = await repository.GetOrCreateCloudAccountAsync(providerName, rec.ExternalAccountId, rec.AccountName, costCenter.Id, ct);
                accountCache[accKey] = account;
            }

            lineItems.Add(new CostLineItem
            {
                ImportBatchId = batchId,
                CloudAccountId = account.Id,
                CostCenterId = costCenter.Id,
                BillingPeriodStart = rec.BillingPeriodStart,
                BillingPeriodEnd = rec.BillingPeriodEnd,
                Provider = providerName,
                ServiceName = rec.ServiceName,
                ServiceCategory = rec.ServiceCategory,
                ResourceId = rec.ResourceId,
                ResourceName = rec.ResourceName,
                ResourceType = rec.ResourceType,
                Region = rec.Region,
                UsageQuantity = rec.UsageQuantity,
                UsageUnit = rec.UsageUnit,
                BilledCost = currencyConverter.ConvertToUsd(rec.BilledCost, rec.Currency, exchangeRates),
                EffectiveCost = currencyConverter.ConvertToUsd(rec.EffectiveCost, rec.Currency, exchangeRates),
                Currency = "USD",
                AvgCpuUtilizationPct = rec.AvgCpuUtilizationPct,
                IsAttached = rec.IsAttached
            });
        }

        if (lineItems.Count == 0)
            throw new InvalidOperationException("No valid FOCUS billing records were provided.");

        var batch = new ImportBatch
        {
            Id = batchId,
            IdempotencyKey = idempotencyKey.Trim(),
            SourceFormat = sourceFormat,
            RecordCount = lineItems.Count,
            TotalBilledCost = lineItems.Sum(x => x.BilledCost)
        };

        await repository.AddImportBatchAsync(batch, lineItems, ct);

        var recommendations = idleAnalyzer.Analyze(lineItems);
        if (recommendations.Count > 0)
            await repository.AddRecommendationsIfNewAsync(recommendations, ct);

        await repository.SaveChangesAsync(ct);

        foreach (var group in lineItems.GroupBy(x => x.Provider))
            metrics.RecordBillingImport(group.Key, group.Count(), group.Sum(x => x.BilledCost));

        var alertsCount = await EvaluateAllBudgetsAsync(ct);

        return new BillingImportResult(
            batch.Id,
            batch.IdempotencyKey,
            WasDuplicate: false,
            batch.RecordCount,
            batch.TotalBilledCost,
            recommendations.Count,
            alertsCount);
    }

    private static BillingImportResult DuplicateResult(ImportBatch existingBatch) =>
        new(
            existingBatch.Id,
            existingBatch.IdempotencyKey,
            WasDuplicate: true,
            existingBatch.RecordCount,
            existingBatch.TotalBilledCost,
            RecommendationsGenerated: 0,
            AlertsTriggered: 0);

    private static async IAsyncEnumerable<FocusBillingRecordInput> ToAsyncEnumerable(IEnumerable<FocusBillingRecordInput> items)
    {
        foreach (var item in items)
            yield return item;

        await Task.CompletedTask;
    }

    public Task<CostSummaryDto> GetCostSummaryAsync(string? provider, string? costCenterCode, CancellationToken ct) =>
        queryService.GetCostSummaryAsync(provider, costCenterCode, ct);

    public async Task<string> ExportCostCsvAsync(string? provider, string? costCenterCode, CancellationToken ct)
    {
        var items = await queryService.GetCostLineItemsForExportAsync(provider, costCenterCode, ct);
        return csvExporter.ExportCostLineItems(items);
    }

    public Task<IReadOnlyList<RecommendationDto>> GetRecommendationsAsync(string? provider, string? status, CancellationToken ct) =>
        repository.GetRecommendationsAsync(provider, status, ct);

    public async Task<RecommendationDto?> ApplyRecommendationAsync(Guid id, ApplyRecommendationRequest request, CancellationToken ct)
    {
        var rec = await repository.GetRecommendationByIdAsync(id, ct);
        if (rec is null)
            return null;

        var wasPending = rec.Status == RecommendationStatus.Pending;
        rec.Apply(request.AppliedBy);
        await repository.SaveChangesAsync(ct);

        if (wasPending)
            metrics.RecordRecommendationApplied(rec.Category.ToString(), rec.EstimatedMonthlySavingsUsd);

        var all = await repository.GetRecommendationsAsync(null, null, ct);
        return all.FirstOrDefault(x => x.Id == id);
    }

    public async Task<BudgetsOverviewDto> GetBudgetsOverviewAsync(int? year, int? month, CancellationToken ct)
    {
        var rows = await repository.GetBudgetsWithSpendAsync(year, month, ct);
        var statuses = rows.Select(r =>
        {
            var eval = budgetGovernance.Evaluate(r.Budget, r.CostCenter, r.ActualSpend);
            return new BudgetStatusDto(
                r.Budget.Id,
                r.CostCenter.Id,
                r.CostCenter.Code,
                r.CostCenter.Name,
                r.Budget.PeriodYear,
                r.Budget.PeriodMonth,
                r.Budget.MonthlyLimitUsd,
                decimal.Round(r.ActualSpend, 2, MidpointRounding.AwayFromZero),
                eval.UtilizationPct,
                eval.Status.ToString());
        }).ToList();

        var alerts = await repository.GetBudgetAlertsAsync(ct);
        return new BudgetsOverviewDto(statuses, alerts);
    }

    public async Task<BudgetStatusDto> UpsertBudgetAsync(CreateBudgetRequest request, CancellationToken ct)
    {
        var costCenter = await repository.GetOrCreateCostCenterAsync(
            request.CostCenterCode,
            string.IsNullOrWhiteSpace(request.CostCenterName) ? request.CostCenterCode : request.CostCenterName,
            ct);

        var budget = await repository.UpsertBudgetAsync(
            costCenter.Id,
            request.PeriodYear,
            request.PeriodMonth,
            request.MonthlyLimitUsd,
            request.WarningThresholdPct,
            request.BreachThresholdPct,
            ct);

        await repository.SaveChangesAsync(ct);
        await EvaluateAllBudgetsAsync(ct);

        var overview = await GetBudgetsOverviewAsync(request.PeriodYear, request.PeriodMonth, ct);
        return overview.Budgets.First(b => b.BudgetId == budget.Id);
    }

    private async Task<int> EvaluateAllBudgetsAsync(CancellationToken ct)
    {
        var rows = await repository.GetBudgetsWithSpendAsync(null, null, ct);
        var alerts = new List<BudgetAlert>();

        foreach (var (budget, costCenter, actualSpend) in rows)
        {
            var eval = budgetGovernance.Evaluate(budget, costCenter, actualSpend);
            if (eval.TriggeredAlert is not null)
            {
                alerts.Add(eval.TriggeredAlert);
                metrics.RecordBudgetAlert(eval.TriggeredAlert.Severity.ToString());
            }
        }

        if (alerts.Count > 0)
        {
            await repository.AddBudgetAlertsIfNewAsync(alerts, ct);
            await repository.SaveChangesAsync(ct);
        }

        return alerts.Count;
    }
}
