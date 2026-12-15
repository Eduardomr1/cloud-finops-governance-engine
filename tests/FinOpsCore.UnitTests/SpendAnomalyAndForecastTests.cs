using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class SpendAnomalyAndForecastTests
{
    private readonly SpendAnomalyDetector _detector = new();
    private readonly MonthlySpendForecaster _forecaster = new();

    [Fact]
    public void Detect_FlagsSpikeExceedingDefaultThreshold()
    {
        var series = new List<DailySpendPoint>
        {
            new(new DateOnly(2026, 12, 1), "AWS", "EC2", 100m),
            new(new DateOnly(2026, 12, 2), "AWS", "EC2", 102m),
            new(new DateOnly(2026, 12, 3), "AWS", "EC2", 98m),
            new(new DateOnly(2026, 12, 4), "AWS", "EC2", 101m),
            new(new DateOnly(2026, 12, 5), "AWS", "EC2", 99m),
            new(new DateOnly(2026, 12, 6), "AWS", "EC2", 100m),
            new(new DateOnly(2026, 12, 7), "AWS", "EC2", 101m),
            new(new DateOnly(2026, 12, 8), "AWS", "EC2", 99m),
            new(new DateOnly(2026, 12, 9), "AWS", "EC2", 100m),
            new(new DateOnly(2026, 12, 10), "AWS", "EC2", 101m),
            new(new DateOnly(2026, 12, 11), "AWS", "EC2", 99m),
            new(new DateOnly(2026, 12, 12), "AWS", "EC2", 450m)
        };

        var anomalies = _detector.Detect(series);

        var anomaly = Assert.Single(anomalies);
        Assert.Equal(new DateOnly(2026, 12, 12), anomaly.Date);
        Assert.Equal("AWS", anomaly.Provider);
        Assert.Equal("EC2", anomaly.ServiceName);
        Assert.Equal(450m, anomaly.ActualSpendUsd);
        Assert.True(anomaly.ZScore >= 2.0m);
        Assert.Equal("Critical", anomaly.Severity);
    }

    [Fact]
    public void Detect_ReturnsEmptyForUniformSpend()
    {
        var series = Enumerable.Range(1, 7)
            .Select(day => new DailySpendPoint(new DateOnly(2026, 12, day), "Azure", "AKS", 250m))
            .ToList();

        var anomalies = _detector.Detect(series);

        Assert.Empty(anomalies);
    }

    [Fact]
    public void Detect_EvaluatesProviderServiceGroupsIndependently()
    {
        var series = new List<DailySpendPoint>
        {
            new(new DateOnly(2026, 12, 1), "AWS", "EC2", 5000m),
            new(new DateOnly(2026, 12, 2), "AWS", "EC2", 5010m),
            new(new DateOnly(2026, 12, 3), "AWS", "EC2", 4990m),
            new(new DateOnly(2026, 12, 4), "AWS", "EC2", 5005m),
            new(new DateOnly(2026, 12, 5), "AWS", "EC2", 4995m),
            new(new DateOnly(2026, 12, 1), "AWS", "S3", 10m),
            new(new DateOnly(2026, 12, 2), "AWS", "S3", 10m),
            new(new DateOnly(2026, 12, 3), "AWS", "S3", 10m),
            new(new DateOnly(2026, 12, 4), "AWS", "S3", 10m),
            new(new DateOnly(2026, 12, 5), "AWS", "S3", 10m),
            new(new DateOnly(2026, 12, 6), "AWS", "S3", 100m)
        };

        var anomalies = _detector.Detect(series);

        var anomaly = Assert.Single(anomalies);
        Assert.Equal("S3", anomaly.ServiceName);
        Assert.Equal(100m, anomaly.ActualSpendUsd);
    }

    [Fact]
    public void ComputeStatistics_SupportsPopulationAndSampleStdDev()
    {
        var values = new decimal[] { 10m, 12m, 23m, 23m, 16m, 23m, 21m, 16m };

        var (popMean, popStdDev) = SpendAnomalyDetector.ComputeStatistics(values, useSampleStdDev: false);
        var (sampleMean, sampleStdDev) = SpendAnomalyDetector.ComputeStatistics(values, useSampleStdDev: true);

        Assert.Equal(18m, popMean);
        Assert.Equal(18m, sampleMean);
        Assert.InRange(popStdDev, 4.89m, 4.90m);
        Assert.InRange(sampleStdDev, 5.23m, 5.24m);
    }

    [Fact]
    public void Detect_ThrowsWhenThresholdIsNotPositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _detector.Detect([], zScoreThreshold: 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => _detector.Detect([], zScoreThreshold: -1.5m));
    }

    [Fact]
    public void Forecast_ComputesLinearProjectionFromMtdAndElapsedDays()
    {
        var result = _forecaster.Forecast(year: 2026, month: 11, monthToDateSpendUsd: 1500m, elapsedDays: 15);

        Assert.Equal(2026, result.Year);
        Assert.Equal(11, result.Month);
        Assert.Equal(30, result.TotalDaysInMonth);
        Assert.Equal(100m, result.DailyRunRateUsd);
        Assert.Equal(1500m, result.RemainingProjectedSpendUsd);
        Assert.Equal(3000m, result.ProjectedMonthEndSpendUsd);
    }

    [Fact]
    public void Forecast_ComputesWeightedProjectionWhenRecentDailySpendProvided()
    {
        // Base rate = 1500 / 15 = 100/day; recent = 200/day -> weighted = 0.6*100 + 0.4*200 = 140/day
        // Remaining 15 days * 140 = 2100 -> total = 1500 + 2100 = 3600
        var result = _forecaster.Forecast(
            year: 2026,
            month: 11,
            monthToDateSpendUsd: 1500m,
            elapsedDays: 15,
            recentDailySpendUsd: 200m);

        Assert.Equal(140m, result.DailyRunRateUsd);
        Assert.Equal(2100m, result.RemainingProjectedSpendUsd);
        Assert.Equal(3600m, result.ProjectedMonthEndSpendUsd);
    }

    [Fact]
    public void Forecast_AtEndOfMonth_ReturnsExactMtdSpend()
    {
        var result = _forecaster.Forecast(year: 2026, month: 12, monthToDateSpendUsd: 4250.75m, elapsedDays: 31);

        Assert.Equal(31, result.TotalDaysInMonth);
        Assert.Equal(0m, result.RemainingProjectedSpendUsd);
        Assert.Equal(4250.75m, result.ProjectedMonthEndSpendUsd);
    }

    [Fact]
    public void Forecast_WithZeroElapsedDays_HandlesGracefully()
    {
        var result = _forecaster.Forecast(year: 2026, month: 12, monthToDateSpendUsd: 0m, elapsedDays: 0);

        Assert.Equal(0m, result.DailyRunRateUsd);
        Assert.Equal(0m, result.ProjectedMonthEndSpendUsd);
    }

    [Fact]
    public async Task AnalyticsService_ReturnsForecastAndAnomaliesFromQueryService()
    {
        var items = new List<CostLineItem>
        {
            CreateLineItem(new DateOnly(2026, 11, 1), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 2), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 3), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 4), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 5), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 6), "AWS", "EC2", 100m),
            CreateLineItem(new DateOnly(2026, 11, 7), "AWS", "EC2", 600m)
        };

        var stubQuery = new StubCostAnalyticsQueryService(items);
        var sut = new FinOpsAnalyticsService(stubQuery, _detector, _forecaster);

        var forecast = await sut.GetSpendForecastAsync(2026, 11, "AWS", null, CancellationToken.None);
        var anomalies = await sut.GetSpendAnomaliesAsync("AWS", null, 2.0m, CancellationToken.None);

        Assert.Equal(2026, forecast.Year);
        Assert.Equal(11, forecast.Month);
        Assert.Equal("AWS", forecast.Provider);
        Assert.Equal(1200m, forecast.MonthToDateSpendUsd);
        Assert.Equal(30, forecast.TotalDaysInMonth);
        Assert.Equal(1200m, forecast.ProjectedMonthEndSpendUsd);

        var anomaly = Assert.Single(anomalies);
        Assert.Equal(new DateOnly(2026, 11, 7), anomaly.Date);
        Assert.Equal(600m, anomaly.ActualSpendUsd);
    }

    private static CostLineItem CreateLineItem(DateOnly date, string provider, string serviceName, decimal effectiveCost) =>
        new()
        {
            BillingPeriodStart = date,
            BillingPeriodEnd = date,
            Provider = provider,
            ServiceName = serviceName,
            ServiceCategory = "Compute",
            ResourceId = $"res-{date:yyyyMMdd}-{serviceName}",
            ResourceName = $"res-{serviceName}",
            ResourceType = "vm",
            Region = "us-east-1",
            UsageQuantity = 1m,
            UsageUnit = "Hours",
            BilledCost = effectiveCost,
            EffectiveCost = effectiveCost
        };

    private sealed class StubCostAnalyticsQueryService(IReadOnlyList<CostLineItem> items) : ICostAnalyticsQueryService
    {
        public Task<CostSummaryDto> GetCostSummaryAsync(string? provider, string? costCenterCode, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<CostLineItem>> GetCostLineItemsForExportAsync(string? provider, string? costCenterCode, CancellationToken ct) =>
            Task.FromResult(items);
    }
}
