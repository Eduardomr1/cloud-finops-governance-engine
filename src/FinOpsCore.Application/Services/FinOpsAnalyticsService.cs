using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.Application.Services;

/// <summary>
/// Application service orchestrating spend anomaly detection and monthly end-of-month
/// spend forecasting over normalized FOCUS cost line items.
/// </summary>
public sealed class FinOpsAnalyticsService(
    ICostAnalyticsQueryService queryService,
    SpendAnomalyDetector anomalyDetector,
    MonthlySpendForecaster forecaster)
{
    public async Task<SpendForecastDto> GetSpendForecastAsync(
        int? year,
        int? month,
        string? provider,
        string? costCenterCode,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var targetYear = year ?? now.Year;
        var targetMonth = month ?? now.Month;

        var items = await queryService.GetCostLineItemsForExportAsync(provider, costCenterCode, ct);

        var dailyPoints = items
            .Where(x => x.BillingPeriodStart.Year == targetYear && x.BillingPeriodStart.Month == targetMonth)
            .GroupBy(x => x.BillingPeriodStart)
            .Select(g => new DailySpendPoint(
                g.Key,
                string.IsNullOrWhiteSpace(provider) ? "All" : provider.Trim(),
                "All",
                g.Sum(x => x.EffectiveCost)))
            .ToList();

        var totalDays = DateTime.DaysInMonth(targetYear, targetMonth);
        int elapsedDays;
        if (targetYear == now.Year && targetMonth == now.Month)
        {
            var maxDataDay = dailyPoints.Count > 0 ? dailyPoints.Max(p => p.Date.Day) : 0;
            elapsedDays = Math.Clamp(Math.Max(now.Day, maxDataDay), 1, totalDays);
        }
        else if (new DateOnly(targetYear, targetMonth, 1) < new DateOnly(now.Year, now.Month, 1))
        {
            elapsedDays = totalDays;
        }
        else
        {
            elapsedDays = 0;
        }

        var forecast = forecaster.ForecastFromDailySeries(targetYear, targetMonth, dailyPoints, elapsedDays);

        return new SpendForecastDto(
            forecast.Year,
            forecast.Month,
            string.IsNullOrWhiteSpace(provider) ? null : provider.Trim(),
            forecast.MonthToDateSpendUsd,
            forecast.ElapsedDays,
            forecast.TotalDaysInMonth,
            forecast.DailyRunRateUsd,
            forecast.ProjectedMonthEndSpendUsd,
            forecast.RemainingProjectedSpendUsd);
    }

    public async Task<IReadOnlyList<SpendAnomalyDto>> GetSpendAnomaliesAsync(
        string? provider,
        string? costCenterCode,
        decimal zScoreThreshold = SpendAnomalyDetector.DefaultZScoreThreshold,
        CancellationToken ct = default)
    {
        var items = await queryService.GetCostLineItemsForExportAsync(provider, costCenterCode, ct);

        var dailyPoints = items
            .GroupBy(x => (x.BillingPeriodStart, x.Provider, x.ServiceName))
            .Select(g => new DailySpendPoint(
                g.Key.BillingPeriodStart,
                g.Key.Provider,
                g.Key.ServiceName,
                g.Sum(x => x.EffectiveCost)))
            .ToList();

        var anomalies = anomalyDetector.Detect(dailyPoints, zScoreThreshold);

        return anomalies
            .Select(a => new SpendAnomalyDto(
                a.Date,
                a.Provider,
                a.ServiceName,
                a.ActualSpendUsd,
                a.MeanUsd,
                a.StdDevUsd,
                a.ZScore,
                a.Severity))
            .ToList();
    }
}
