using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;

namespace FinOpsCore.Domain.Services;

public sealed record SavingsSummaryResult(
    decimal PendingMonthlyUsd,
    decimal RealizedMonthlyUsd,
    decimal RealizedAnnualUsd,
    int PendingCount,
    int AppliedCount,
    int DismissedCount,
    decimal CaptureRatePct);

/// <summary>
/// Aggregates pending, realized, and dismissed optimization recommendations
/// into monthly/annual savings totals and capture rate metrics.
/// </summary>
public sealed class SavingsSummaryCalculator
{
    public SavingsSummaryResult Calculate(IEnumerable<OptimizationRecommendation> recommendations)
    {
        ArgumentNullException.ThrowIfNull(recommendations);

        decimal pendingMonthly = 0m;
        decimal realizedMonthly = 0m;
        decimal realizedAnnual = 0m;
        int pendingCount = 0;
        int appliedCount = 0;
        int dismissedCount = 0;

        foreach (var rec in recommendations)
        {
            switch (rec.Status)
            {
                case RecommendationStatus.Pending:
                    pendingMonthly += rec.EstimatedMonthlySavingsUsd;
                    pendingCount++;
                    break;
                case RecommendationStatus.Applied:
                    realizedMonthly += rec.EstimatedMonthlySavingsUsd;
                    realizedAnnual += rec.EstimatedAnnualSavingsUsd;
                    appliedCount++;
                    break;
                case RecommendationStatus.Dismissed:
                    dismissedCount++;
                    break;
            }
        }

        var pendingMonthlyRounded = decimal.Round(pendingMonthly, 2, MidpointRounding.AwayFromZero);
        var realizedMonthlyRounded = decimal.Round(realizedMonthly, 2, MidpointRounding.AwayFromZero);
        var realizedAnnualRounded = decimal.Round(realizedAnnual, 2, MidpointRounding.AwayFromZero);

        var totalAddressableMonthly = pendingMonthly + realizedMonthly;
        var captureRatePct = totalAddressableMonthly > 0m
            ? decimal.Round((realizedMonthly / totalAddressableMonthly) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new SavingsSummaryResult(
            pendingMonthlyRounded,
            realizedMonthlyRounded,
            realizedAnnualRounded,
            pendingCount,
            appliedCount,
            dismissedCount,
            captureRatePct);
    }
}
