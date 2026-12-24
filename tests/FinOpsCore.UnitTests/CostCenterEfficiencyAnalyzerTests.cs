using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class CostCenterEfficiencyAnalyzerTests
{
    private readonly CostCenterEfficiencyAnalyzer _analyzer = new();

    private static CostCenter CreateCostCenter(string code, string name) => new()
    {
        Id = Guid.NewGuid(),
        Code = code,
        Name = name,
        OwnerEmail = $"{code.ToLowerInvariant()}@finopscore.dev",
        Department = "Engineering"
    };

    private static CostLineItem CreateLineItem(Guid costCenterId, decimal effectiveCost) => new()
    {
        ImportBatchId = Guid.NewGuid(),
        CloudAccountId = Guid.NewGuid(),
        CostCenterId = costCenterId,
        BillingPeriodStart = new DateOnly(2026, 12, 1),
        BillingPeriodEnd = new DateOnly(2026, 12, 31),
        Provider = "AWS",
        ServiceName = "AmazonEC2",
        ServiceCategory = "Compute",
        ResourceId = $"res-{Guid.NewGuid():N}",
        ResourceName = "app-node",
        ResourceType = "EC2",
        Region = "us-east-1",
        UsageQuantity = 100m,
        UsageUnit = "Hours",
        BilledCost = effectiveCost,
        EffectiveCost = effectiveCost
    };

    private static OptimizationRecommendation CreateRecommendation(
        Guid costCenterId,
        decimal monthlySavingsUsd,
        RecommendationStatus status = RecommendationStatus.Pending) => new()
        {
            CloudAccountId = Guid.NewGuid(),
            CostCenterId = costCenterId,
            Provider = "AWS",
            ResourceId = $"rec-{Guid.NewGuid():N}",
            ResourceName = "idle-node",
            ResourceType = "EC2",
            Category = RecommendationCategory.UnderutilizedCompute,
            Title = "Rightsize compute instance",
            Rationale = "Low CPU utilization",
            EstimatedMonthlySavingsUsd = monthlySavingsUsd,
            EstimatedAnnualSavingsUsd = monthlySavingsUsd * 12m,
            Status = status
        };

    private static Budget CreateBudget(Guid costCenterId, decimal monthlyLimitUsd, int year = 2026, int month = 12) => new()
    {
        CostCenterId = costCenterId,
        PeriodYear = year,
        PeriodMonth = month,
        MonthlyLimitUsd = monthlyLimitUsd
    };

    [Theory]
    [InlineData(1000, 50, "A", 5.00)]
    [InlineData(1000, 150, "B", 15.00)]
    [InlineData(1000, 300, "C", 30.00)]
    [InlineData(1000, 301, "D", 30.10)]
    public void Analyze_WasteRatioThresholds_AssignsExpectedEfficiencyGrade(
        decimal spendUsd,
        decimal pendingWasteUsd,
        string expectedGrade,
        decimal expectedWasteRatioPct)
    {
        var cc = CreateCostCenter("CC-100", "Platform");
        var lineItems = new[] { CreateLineItem(cc.Id, spendUsd) };
        var recommendations = new[] { CreateRecommendation(cc.Id, pendingWasteUsd) };

        var results = _analyzer.Analyze([cc], lineItems, [], recommendations);

        var item = Assert.Single(results);
        Assert.Equal("CC-100", item.CostCenterCode);
        Assert.Equal("Platform", item.CostCenterName);
        Assert.Equal(spendUsd, item.TotalEffectiveSpendUsd);
        Assert.Equal(pendingWasteUsd, item.PendingWasteUsd);
        Assert.Equal(expectedWasteRatioPct, item.WasteRatioPct);
        Assert.Null(item.BudgetUtilizationPct);
        Assert.Equal(expectedGrade, item.EfficiencyGrade);
    }

    [Fact]
    public void Analyze_ZeroSpendWithNoWaste_ReturnsZeroRatioAndGradeA()
    {
        var cc = CreateCostCenter("CC-ZERO", "Sandbox");

        var results = _analyzer.Analyze([cc], [], [], []);

        var item = Assert.Single(results);
        Assert.Equal(0m, item.TotalEffectiveSpendUsd);
        Assert.Equal(0m, item.PendingWasteUsd);
        Assert.Equal(0m, item.WasteRatioPct);
        Assert.Null(item.BudgetUtilizationPct);
        Assert.Equal("A", item.EfficiencyGrade);
    }

    [Fact]
    public void Analyze_ZeroSpendWithPendingWaste_ReturnsHundredPercentWasteAndGradeD()
    {
        var cc = CreateCostCenter("CC-ORPHAN", "Orphaned");
        var recommendations = new[] { CreateRecommendation(cc.Id, 250m) };

        var results = _analyzer.Analyze([cc], [], [], recommendations);

        var item = Assert.Single(results);
        Assert.Equal(0m, item.TotalEffectiveSpendUsd);
        Assert.Equal(250m, item.PendingWasteUsd);
        Assert.Equal(100m, item.WasteRatioPct);
        Assert.Equal("D", item.EfficiencyGrade);
    }

    [Fact]
    public void Analyze_IgnoresNonPendingRecommendationsAndComputesBudgetUtilization()
    {
        var cc = CreateCostCenter("CC-FIN", "FinOps");
        var lineItems = new[] { CreateLineItem(cc.Id, 800m), CreateLineItem(cc.Id, 200m) };
        var budgets = new[]
        {
            CreateBudget(cc.Id, 1000m, 2026, 11),
            CreateBudget(cc.Id, 2000m, 2026, 12)
        };
        var recommendations = new[]
        {
            CreateRecommendation(cc.Id, 100m, RecommendationStatus.Pending),
            CreateRecommendation(cc.Id, 400m, RecommendationStatus.Applied),
            CreateRecommendation(cc.Id, 300m, RecommendationStatus.Dismissed)
        };

        var results = _analyzer.Analyze([cc], lineItems, budgets, recommendations);

        var item = Assert.Single(results);
        Assert.Equal(1000m, item.TotalEffectiveSpendUsd);
        Assert.Equal(100m, item.PendingWasteUsd);
        Assert.Equal(10.00m, item.WasteRatioPct);
        Assert.Equal(50.00m, item.BudgetUtilizationPct);
        Assert.Equal("B", item.EfficiencyGrade);
    }

    [Fact]
    public void Analyze_OrdersByWasteRatioAscendingThenSpendDescending()
    {
        var ccHighWaste = CreateCostCenter("CC-HIGH", "High Waste");
        var ccLowSpendTie = CreateCostCenter("CC-LOW-TIE", "Low Spend Tie");
        var ccHighSpendTie = CreateCostCenter("CC-HIGH-TIE", "High Spend Tie");

        var lineItems = new[]
        {
            CreateLineItem(ccHighWaste.Id, 1000m),
            CreateLineItem(ccLowSpendTie.Id, 500m),
            CreateLineItem(ccHighSpendTie.Id, 2000m)
        };

        var recommendations = new[]
        {
            CreateRecommendation(ccHighWaste.Id, 250m),   // 25% waste
            CreateRecommendation(ccLowSpendTie.Id, 25m),  // 5% waste, $500 spend
            CreateRecommendation(ccHighSpendTie.Id, 100m) // 5% waste, $2000 spend
        };

        var results = _analyzer.Analyze(
            [ccHighWaste, ccLowSpendTie, ccHighSpendTie],
            lineItems,
            [],
            recommendations);

        Assert.Equal(3, results.Count);
        Assert.Equal("CC-HIGH-TIE", results[0].CostCenterCode);
        Assert.Equal("CC-LOW-TIE", results[1].CostCenterCode);
        Assert.Equal("CC-HIGH", results[2].CostCenterCode);
    }
}
