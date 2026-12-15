using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FinOpsCore.Infrastructure.Persistence;

public sealed class FinOpsRepository(FinOpsDbContext db) : IFinOpsRepository
{
    public Task<ImportBatch?> GetImportBatchByKeyAsync(string idempotencyKey, CancellationToken ct) =>
        db.ImportBatches.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, ct);

    public async Task<CostCenter> GetOrCreateCostCenterAsync(string code, string name, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var existing = await db.CostCenters.FirstOrDefaultAsync(x => x.Code == normalizedCode, ct);
        if (existing is not null)
            return existing;

        var created = new CostCenter
        {
            Code = normalizedCode,
            Name = string.IsNullOrWhiteSpace(name) ? normalizedCode : name.Trim(),
            OwnerEmail = $"{normalizedCode.ToLowerInvariant()}@finopscore.io",
            Department = "Engineering"
        };

        db.CostCenters.Add(created);
        await db.SaveChangesAsync(ct);
        return created;
    }

    public async Task<CloudAccount> GetOrCreateCloudAccountAsync(string provider, string externalAccountId, string accountName, Guid costCenterId, CancellationToken ct)
    {
        var existing = await db.CloudAccounts.FirstOrDefaultAsync(
            x => x.Provider == provider && x.ExternalAccountId == externalAccountId, ct);

        if (existing is not null)
            return existing;

        var created = new CloudAccount
        {
            Provider = provider,
            ExternalAccountId = externalAccountId.Trim(),
            AccountName = string.IsNullOrWhiteSpace(accountName) ? externalAccountId : accountName.Trim(),
            Environment = "Production",
            CostCenterId = costCenterId
        };

        db.CloudAccounts.Add(created);
        await db.SaveChangesAsync(ct);
        return created;
    }

    public async Task AddImportBatchAsync(ImportBatch batch, IReadOnlyList<CostLineItem> lineItems, CancellationToken ct)
    {
        await db.ImportBatches.AddAsync(batch, ct);
        await db.CostLineItems.AddRangeAsync(lineItems, ct);
    }

    public async Task AddRecommendationsIfNewAsync(IReadOnlyList<OptimizationRecommendation> recommendations, CancellationToken ct)
    {
        var pendingResourceIds = await db.OptimizationRecommendations
            .Where(x => x.Status == RecommendationStatus.Pending)
            .Select(x => x.ResourceId)
            .ToListAsync(ct);

        var existingSet = new HashSet<string>(pendingResourceIds, StringComparer.OrdinalIgnoreCase);
        var toAdd = recommendations.Where(r => existingSet.Add(r.ResourceId)).ToList();

        if (toAdd.Count > 0)
            await db.OptimizationRecommendations.AddRangeAsync(toAdd, ct);
    }

    public async Task<IReadOnlyList<RecommendationDto>> GetRecommendationsAsync(string? provider, string? status, CancellationToken ct)
    {
        var query = from r in db.OptimizationRecommendations.AsNoTracking()
                    join cc in db.CostCenters.AsNoTracking() on r.CostCenterId equals cc.Id
                    select new { Rec = r, CostCenterCode = cc.Code };

        if (!string.IsNullOrWhiteSpace(provider))
            query = query.Where(x => x.Rec.Provider == provider);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RecommendationStatus>(status, true, out var parsedStatus))
            query = query.Where(x => x.Rec.Status == parsedStatus);

        var rows = (await query.ToListAsync(ct))
            .OrderByDescending(x => x.Rec.EstimatedMonthlySavingsUsd)
            .ToList();

        return rows.Select(x => new RecommendationDto(
            x.Rec.Id,
            x.Rec.Provider,
            x.CostCenterCode,
            x.Rec.ResourceId,
            x.Rec.ResourceName,
            x.Rec.ResourceType,
            x.Rec.Category.ToString(),
            x.Rec.Title,
            x.Rec.Rationale,
            x.Rec.EstimatedMonthlySavingsUsd,
            x.Rec.EstimatedAnnualSavingsUsd,
            x.Rec.Status.ToString(),
            x.Rec.AppliedBy,
            x.Rec.AppliedAtUtc)).ToList();
    }

    public Task<OptimizationRecommendation?> GetRecommendationByIdAsync(Guid id, CancellationToken ct) =>
        db.OptimizationRecommendations.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Budget> UpsertBudgetAsync(
        Guid costCenterId, int year, int month, decimal monthlyLimitUsd, decimal warningPct, decimal breachPct, CancellationToken ct)
    {
        var existing = await db.Budgets.FirstOrDefaultAsync(
            x => x.CostCenterId == costCenterId && x.PeriodYear == year && x.PeriodMonth == month, ct);

        if (existing is not null)
        {
            existing.MonthlyLimitUsd = monthlyLimitUsd;
            existing.WarningThresholdPct = warningPct;
            existing.BreachThresholdPct = breachPct;
            existing.UpdatedAtUtc = DateTime.UtcNow;
            return existing;
        }

        var created = new Budget
        {
            CostCenterId = costCenterId,
            PeriodYear = year,
            PeriodMonth = month,
            MonthlyLimitUsd = monthlyLimitUsd,
            WarningThresholdPct = warningPct,
            BreachThresholdPct = breachPct
        };

        await db.Budgets.AddAsync(created, ct);
        return created;
    }

    public async Task<IReadOnlyList<(Budget Budget, CostCenter CostCenter, decimal ActualSpend)>> GetBudgetsWithSpendAsync(
        int? year, int? month, CancellationToken ct)
    {
        var budgetsQuery = from b in db.Budgets.AsNoTracking()
                           join cc in db.CostCenters.AsNoTracking() on b.CostCenterId equals cc.Id
                           select new { Budget = b, CostCenter = cc };

        if (year.HasValue)
            budgetsQuery = budgetsQuery.Where(x => x.Budget.PeriodYear == year.Value);
        if (month.HasValue)
            budgetsQuery = budgetsQuery.Where(x => x.Budget.PeriodMonth == month.Value);

        var budgets = await budgetsQuery.ToListAsync(ct);
        var lineItems = await db.CostLineItems.AsNoTracking()
            .Select(x => new { x.CostCenterId, x.BillingPeriodStart, x.EffectiveCost })
            .ToListAsync(ct);

        return budgets.Select(b =>
        {
            var spend = lineItems
                .Where(li => li.CostCenterId == b.Budget.CostCenterId
                    && li.BillingPeriodStart.Year == b.Budget.PeriodYear
                    && li.BillingPeriodStart.Month == b.Budget.PeriodMonth)
                .Sum(li => li.EffectiveCost);

            return (b.Budget, b.CostCenter, spend);
        }).ToList();
    }

    public async Task AddBudgetAlertsIfNewAsync(IReadOnlyList<BudgetAlert> alerts, CancellationToken ct)
    {
        var activeAlerts = await db.BudgetAlerts
            .Where(x => !x.IsAcknowledged)
            .Select(x => new { x.BudgetId, x.Severity })
            .ToListAsync(ct);

        var toAdd = alerts
            .Where(a => !activeAlerts.Any(e => e.BudgetId == a.BudgetId && e.Severity == a.Severity))
            .ToList();

        if (toAdd.Count > 0)
            await db.BudgetAlerts.AddRangeAsync(toAdd, ct);
    }

    public async Task<IReadOnlyList<BudgetAlertDto>> GetBudgetAlertsAsync(CancellationToken ct)
    {
        var rows = await (from a in db.BudgetAlerts.AsNoTracking()
                          join cc in db.CostCenters.AsNoTracking() on a.CostCenterId equals cc.Id
                          orderby a.TriggeredAtUtc descending
                          select new BudgetAlertDto(
                              a.Id,
                              a.CostCenterId,
                              cc.Code,
                              a.Severity.ToString(),
                              a.ConsumedAmountUsd,
                              a.BudgetLimitUsd,
                              a.UtilizationPct,
                              a.Message,
                              a.IsAcknowledged,
                              a.TriggeredAtUtc))
            .ToListAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyDictionary<string, decimal>> GetExchangeRatesToUsdAsync(CancellationToken ct)
    {
        var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["USD"] = 1.000000m,
            ["EUR"] = 1.085000m,
            ["GBP"] = 1.270000m,
            ["MXN"] = 0.050000m
        };

        var dbRates = await db.ExchangeRates.AsNoTracking().ToListAsync(ct);
        foreach (var r in dbRates)
            rates[r.CurrencyCode] = r.RateToUsd;

        return rates;
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
