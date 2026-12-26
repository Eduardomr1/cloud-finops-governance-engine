using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Domain.Services;

public sealed record SimulatedThresholdAlert(
    decimal ThresholdPct,
    string Severity,
    bool TriggeredByProjection,
    bool TriggeredByUpperBound,
    int? ProjectedCrossingDay,
    string Message);

public sealed record BudgetBurnRateSimulationResult(
    Guid BudgetId,
    string CostCenterCode,
    string CostCenterName,
    int PeriodYear,
    int PeriodMonth,
    decimal MonthlyLimitUsd,
    decimal MonthToDateSpendUsd,
    int ElapsedDays,
    int TotalDaysInMonth,
    decimal DailyBurnRateUsd,
    decimal ProjectedMonthEndSpendUsd,
    decimal LowerBoundMonthEndUsd,
    decimal UpperBoundMonthEndUsd,
    decimal ProjectedUtilizationPct,
    string SimulatedGovernanceStatus,
    int AnomalyCount,
    bool HasCriticalAnomaly,
    IReadOnlyList<SimulatedThresholdAlert> SimulatedAlerts);

/// <summary>
/// Projects end-of-month budget consumption with a 95% confidence band derived from
/// daily spend variance, integrates anomaly detection (ADR-002), and simulates
/// 80% (Warning), 100% (Breach), and 120% (Critical) burn-rate threshold alerts.
/// </summary>
public sealed class BudgetBurnRateSimulator(
    MonthlySpendForecaster forecaster,
    SpendAnomalyDetector anomalyDetector)
{
    public const decimal ConfidenceZ95 = 1.96m;
    public const decimal CriticalThresholdPct = 120m;

    public BudgetBurnRateSimulationResult Simulate(
        Budget budget,
        CostCenter costCenter,
        IEnumerable<DailySpendPoint> dailyPoints,
        int? elapsedDays = null,
        decimal zScoreThreshold = SpendAnomalyDetector.DefaultZScoreThreshold)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(costCenter);
        ArgumentNullException.ThrowIfNull(dailyPoints);

        if (budget.MonthlyLimitUsd <= 0m)
            throw new InvalidOperationException("Monthly budget limit must be greater than zero.");

        var pointList = dailyPoints.ToList();
        var forecast = forecaster.ForecastFromDailySeries(
            budget.PeriodYear,
            budget.PeriodMonth,
            pointList,
            elapsedDays);

        var dailyTotals = pointList
            .Where(p => p.Date.Year == budget.PeriodYear && p.Date.Month == budget.PeriodMonth)
            .GroupBy(p => p.Date.Day)
            .Select(g => g.Sum(x => x.AmountUsd))
            .ToList();

        var (_, dailyStdDev) = SpendAnomalyDetector.ComputeStatistics(dailyTotals, useSampleStdDev: false);
        var remainingDays = Math.Max(0, forecast.TotalDaysInMonth - forecast.ElapsedDays);

        var confidenceMargin = remainingDays > 0 && dailyStdDev > 0m
            ? Round2(ConfidenceZ95 * dailyStdDev * (decimal)Math.Sqrt(remainingDays))
            : 0m;

        var lowerBound = Math.Max(
            forecast.MonthToDateSpendUsd,
            Round2(forecast.ProjectedMonthEndSpendUsd - confidenceMargin));
        var upperBound = Round2(forecast.ProjectedMonthEndSpendUsd + confidenceMargin);

        var anomalies = anomalyDetector.Detect(pointList, zScoreThreshold);
        var hasCriticalAnomaly = anomalies.Any(a =>
            string.Equals(a.Severity, "Critical", StringComparison.OrdinalIgnoreCase));

        var projectedUtilizationPct = Round2((forecast.ProjectedMonthEndSpendUsd / budget.MonthlyLimitUsd) * 100m);
        var upperUtilizationPct = Round2((upperBound / budget.MonthlyLimitUsd) * 100m);

        var warningPct = budget.WarningThresholdPct > 0m ? budget.WarningThresholdPct : 80m;
        var breachPct = budget.BreachThresholdPct > 0m ? budget.BreachThresholdPct : 100m;
        var criticalPct = Math.Max(CriticalThresholdPct, breachPct + 20m);

        var simulatedStatus = projectedUtilizationPct >= criticalPct
            ? "Critical"
            : projectedUtilizationPct >= breachPct
                ? "Breach"
                : projectedUtilizationPct >= warningPct
                    ? "Warning"
                    : "Healthy";

        var thresholds = new (decimal Pct, string Severity)[]
        {
            (warningPct, "Warning"),
            (breachPct, "Breach"),
            (criticalPct, "Critical")
        };

        var alerts = new List<SimulatedThresholdAlert>(thresholds.Length);
        foreach (var (thresholdPct, severity) in thresholds)
        {
            var thresholdAmount = budget.MonthlyLimitUsd * (thresholdPct / 100m);
            var triggeredByProjection = projectedUtilizationPct >= thresholdPct;
            var triggeredByUpper = upperUtilizationPct >= thresholdPct;

            int? crossingDay = null;
            if (forecast.DailyRunRateUsd > 0m)
            {
                var estimatedDay = (int)Math.Ceiling(thresholdAmount / forecast.DailyRunRateUsd);
                if (estimatedDay >= 1 && estimatedDay <= forecast.TotalDaysInMonth)
                    crossingDay = estimatedDay;
            }

            var message = triggeredByProjection
                ? $"{costCenter.Code} projected to reach {projectedUtilizationPct:F2}% (>= {thresholdPct:F0}% {severity} threshold) by day {crossingDay ?? forecast.TotalDaysInMonth}."
                : triggeredByUpper
                    ? $"{costCenter.Code} upper confidence bound (${upperBound:F2}) risks crossing {thresholdPct:F0}% {severity} threshold."
                    : $"{costCenter.Code} remains below {thresholdPct:F0}% {severity} threshold under current burn rate.";

            alerts.Add(new SimulatedThresholdAlert(
                thresholdPct,
                severity,
                triggeredByProjection,
                triggeredByUpper,
                crossingDay,
                message));
        }

        return new BudgetBurnRateSimulationResult(
            budget.Id,
            costCenter.Code,
            costCenter.Name,
            budget.PeriodYear,
            budget.PeriodMonth,
            budget.MonthlyLimitUsd,
            forecast.MonthToDateSpendUsd,
            forecast.ElapsedDays,
            forecast.TotalDaysInMonth,
            forecast.DailyRunRateUsd,
            forecast.ProjectedMonthEndSpendUsd,
            lowerBound,
            upperBound,
            projectedUtilizationPct,
            simulatedStatus,
            anomalies.Count,
            hasCriticalAnomaly,
            alerts);
    }

    private static decimal Round2(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
