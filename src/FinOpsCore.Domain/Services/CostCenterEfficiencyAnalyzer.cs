using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;

namespace FinOpsCore.Domain.Services;

public sealed record CostCenterEfficiencyResult(
    string CostCenterCode,
    string CostCenterName,
    decimal TotalEffectiveSpendUsd,
    decimal PendingWasteUsd,
    decimal WasteRatioPct,
    decimal? BudgetUtilizationPct,
    string EfficiencyGrade);

/// <summary>
/// Evaluates cost center efficiency by comparing effective cloud spend against
/// pending optimization waste and configured monthly budgets.
/// </summary>
public sealed class CostCenterEfficiencyAnalyzer
{
    public IReadOnlyList<CostCenterEfficiencyResult> Analyze(
        IEnumerable<CostCenter> costCenters,
        IEnumerable<CostLineItem> lineItems,
        IEnumerable<Budget> budgets,
        IEnumerable<OptimizationRecommendation> recommendations)
    {
        ArgumentNullException.ThrowIfNull(costCenters);
        ArgumentNullException.ThrowIfNull(lineItems);
        ArgumentNullException.ThrowIfNull(budgets);
        ArgumentNullException.ThrowIfNull(recommendations);

        var spendByCostCenter = lineItems
            .GroupBy(x => x.CostCenterId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.EffectiveCost));

        var pendingWasteByCostCenter = recommendations
            .Where(x => x.Status == RecommendationStatus.Pending)
            .GroupBy(x => x.CostCenterId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.EstimatedMonthlySavingsUsd));

        var latestBudgetByCostCenter = budgets
            .GroupBy(x => x.CostCenterId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(b => b.PeriodYear)
                    .ThenByDescending(b => b.PeriodMonth)
                    .First());

        var results = new List<CostCenterEfficiencyResult>();

        foreach (var costCenter in costCenters)
        {
            var rawSpend = spendByCostCenter.GetValueOrDefault(costCenter.Id, 0m);
            var rawPendingWaste = pendingWasteByCostCenter.GetValueOrDefault(costCenter.Id, 0m);

            var totalSpendRounded = decimal.Round(rawSpend, 2, MidpointRounding.AwayFromZero);
            var pendingWasteRounded = decimal.Round(rawPendingWaste, 2, MidpointRounding.AwayFromZero);

            var wasteRatioPct = rawSpend > 0m
                ? decimal.Round((rawPendingWaste / rawSpend) * 100m, 2, MidpointRounding.AwayFromZero)
                : (rawPendingWaste > 0m ? 100m : 0m);

            decimal? budgetUtilizationPct = null;
            if (latestBudgetByCostCenter.TryGetValue(costCenter.Id, out var budget) && budget.MonthlyLimitUsd > 0m)
            {
                budgetUtilizationPct = decimal.Round(
                    (rawSpend / budget.MonthlyLimitUsd) * 100m,
                    2,
                    MidpointRounding.AwayFromZero);
            }

            var grade = ClassifyGrade(wasteRatioPct);

            results.Add(new CostCenterEfficiencyResult(
                costCenter.Code,
                costCenter.Name,
                totalSpendRounded,
                pendingWasteRounded,
                wasteRatioPct,
                budgetUtilizationPct,
                grade));
        }

        return results
            .OrderBy(x => x.WasteRatioPct)
            .ThenByDescending(x => x.TotalEffectiveSpendUsd)
            .ThenBy(x => x.CostCenterCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string ClassifyGrade(decimal wasteRatioPct) => wasteRatioPct switch
    {
        <= 5m => "A",
        <= 15m => "B",
        <= 30m => "C",
        _ => "D"
    };
}
