using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class BudgetBurnRateSimulatorTests
{
    private readonly BudgetBurnRateSimulator _simulator = new(
        new MonthlySpendForecaster(),
        new SpendAnomalyDetector());

    private static CostCenter CreateCostCenter(string code = "CC-ENG", string name = "Engineering") => new()
    {
        Id = Guid.NewGuid(),
        Code = code,
        Name = name,
        OwnerEmail = "eng@finopscore.dev",
        Department = "Engineering"
    };

    private static Budget CreateBudget(Guid costCenterId, decimal limitUsd, int year = 2026, int month = 12) => new()
    {
        CostCenterId = costCenterId,
        PeriodYear = year,
        PeriodMonth = month,
        MonthlyLimitUsd = limitUsd,
        WarningThresholdPct = 80m,
        BreachThresholdPct = 100m
    };

    [Fact]
    public void Simulate_SteadyBurnExceeding120Pct_TriggersWarningBreachAndCriticalAlerts()
    {
        var cc = CreateCostCenter();
        var budget = CreateBudget(cc.Id, limitUsd: 1000m, year: 2026, month: 11); // 30 days
        // 10 days elapsed at $50/day => MTD $500, projected $1500 (150% of $1000 budget)
        var points = Enumerable.Range(1, 10)
            .Select(day => new DailySpendPoint(new DateOnly(2026, 11, day), "AWS", "Amazon EC2", 50m))
            .ToList();

        var result = _simulator.Simulate(budget, cc, points, elapsedDays: 10);

        Assert.Equal("CC-ENG", result.CostCenterCode);
        Assert.Equal(500.00m, result.MonthToDateSpendUsd);
        Assert.Equal(50.00m, result.DailyBurnRateUsd);
        Assert.Equal(1500.00m, result.ProjectedMonthEndSpendUsd);
        Assert.Equal(1500.00m, result.LowerBoundMonthEndUsd); // zero variance => tight interval
        Assert.Equal(1500.00m, result.UpperBoundMonthEndUsd);
        Assert.Equal(150.00m, result.ProjectedUtilizationPct);
        Assert.Equal("Critical", result.SimulatedGovernanceStatus);
        Assert.Equal(0, result.AnomalyCount);

        Assert.Equal(3, result.SimulatedAlerts.Count);
        var warn = Assert.Single(result.SimulatedAlerts, a => a.ThresholdPct == 80m);
        var breach = Assert.Single(result.SimulatedAlerts, a => a.ThresholdPct == 100m);
        var critical = Assert.Single(result.SimulatedAlerts, a => a.ThresholdPct == 120m);

        Assert.True(warn.TriggeredByProjection);
        Assert.Equal(16, warn.ProjectedCrossingDay); // $800 / $50 = day 16
        Assert.True(breach.TriggeredByProjection);
        Assert.Equal(20, breach.ProjectedCrossingDay); // $1000 / $50 = day 20
        Assert.True(critical.TriggeredByProjection);
        Assert.Equal(24, critical.ProjectedCrossingDay); // $1200 / $50 = day 24
    }

    [Fact]
    public void Simulate_VolatileSpendWithAnomaly_ProducesConfidenceBandAndDetectsAnomaly()
    {
        var cc = CreateCostCenter();
        var budget = CreateBudget(cc.Id, limitUsd: 3500m, year: 2026, month: 11); // 30 days
        var points = new List<DailySpendPoint>();
        for (var day = 1; day <= 9; day++)
            points.Add(new DailySpendPoint(new DateOnly(2026, 11, day), "AWS", "Amazon EC2", 100m));
        // Day 10 spike: $400 (Z-score = 3.0 -> Critical anomaly)
        points.Add(new DailySpendPoint(new DateOnly(2026, 11, 10), "AWS", "Amazon EC2", 400m));

        var result = _simulator.Simulate(budget, cc, points, elapsedDays: 10);

        Assert.True(result.LowerBoundMonthEndUsd >= result.MonthToDateSpendUsd);
        Assert.True(result.LowerBoundMonthEndUsd < result.ProjectedMonthEndSpendUsd);
        Assert.True(result.UpperBoundMonthEndUsd > result.ProjectedMonthEndSpendUsd);
        Assert.Equal(1, result.AnomalyCount);
        Assert.True(result.HasCriticalAnomaly);
    }

    [Fact]
    public void Simulate_LowBurnRate_RemainsHealthyWithNoTriggeredProjectionAlerts()
    {
        var cc = CreateCostCenter();
        var budget = CreateBudget(cc.Id, limitUsd: 5000m, year: 2026, month: 11);
        var points = Enumerable.Range(1, 10)
            .Select(day => new DailySpendPoint(new DateOnly(2026, 11, day), "GCP", "Compute Engine", 50m))
            .ToList();

        var result = _simulator.Simulate(budget, cc, points, elapsedDays: 10);

        Assert.Equal(1500.00m, result.ProjectedMonthEndSpendUsd);
        Assert.Equal(30.00m, result.ProjectedUtilizationPct);
        Assert.Equal("Healthy", result.SimulatedGovernanceStatus);
        Assert.All(result.SimulatedAlerts, a => Assert.False(a.TriggeredByProjection));
    }
}
