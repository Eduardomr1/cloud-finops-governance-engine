using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;

namespace FinOpsCore.Domain.Services;

public sealed record BudgetEvaluationResult(
    BudgetGovernanceStatus Status,
    decimal UtilizationPct,
    BudgetAlert? TriggeredAlert);

/// <summary>
/// Evaluates monthly cloud spend against configured cost center budgets
/// and generates Warning (>= 80%) or Breach (>= 100%) governance alerts.
/// </summary>
public sealed class BudgetGovernanceService
{
    public BudgetEvaluationResult Evaluate(Budget budget, CostCenter costCenter, decimal actualSpendUsd)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(costCenter);

        if (budget.MonthlyLimitUsd <= 0m)
            throw new InvalidOperationException("Monthly budget limit must be greater than zero.");

        var utilizationPct = decimal.Round((actualSpendUsd / budget.MonthlyLimitUsd) * 100m, 2, MidpointRounding.AwayFromZero);

        if (utilizationPct >= budget.BreachThresholdPct)
        {
            var alert = BuildAlert(budget, costCenter, AlertSeverity.Breach, actualSpendUsd, utilizationPct);
            return new BudgetEvaluationResult(BudgetGovernanceStatus.Breach, utilizationPct, alert);
        }

        if (utilizationPct >= budget.WarningThresholdPct)
        {
            var alert = BuildAlert(budget, costCenter, AlertSeverity.Warning, actualSpendUsd, utilizationPct);
            return new BudgetEvaluationResult(BudgetGovernanceStatus.Warning, utilizationPct, alert);
        }

        return new BudgetEvaluationResult(BudgetGovernanceStatus.Healthy, utilizationPct, null);
    }

    private static BudgetAlert BuildAlert(
        Budget budget,
        CostCenter costCenter,
        AlertSeverity severity,
        decimal actualSpendUsd,
        decimal utilizationPct) =>
        new()
        {
            BudgetId = budget.Id,
            CostCenterId = costCenter.Id,
            Severity = severity,
            ConsumedAmountUsd = decimal.Round(actualSpendUsd, 2, MidpointRounding.AwayFromZero),
            BudgetLimitUsd = budget.MonthlyLimitUsd,
            UtilizationPct = utilizationPct,
            Message = $"{costCenter.Code} ({costCenter.Name}) reached {utilizationPct:F2}% of monthly budget (${actualSpendUsd:F2} / ${budget.MonthlyLimitUsd:F2})."
        };
}
