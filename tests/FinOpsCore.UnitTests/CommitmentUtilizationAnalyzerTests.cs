using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class CommitmentUtilizationAnalyzerTests
{
    private readonly CommitmentUtilizationAnalyzer _analyzer = new();

    private static CostCenter CreateCostCenter(string code, string name) => new()
    {
        Id = Guid.NewGuid(),
        Code = code,
        Name = name,
        OwnerEmail = $"{code.ToLowerInvariant()}@finopscore.dev",
        Department = "Platform"
    };

    private static CostLineItem CreateLineItem(
        Guid costCenterId,
        string provider,
        string serviceName,
        string serviceCategory,
        decimal billedCost,
        decimal effectiveCost) => new()
        {
            ImportBatchId = Guid.NewGuid(),
            CloudAccountId = Guid.NewGuid(),
            CostCenterId = costCenterId,
            BillingPeriodStart = new DateOnly(2026, 12, 1),
            BillingPeriodEnd = new DateOnly(2026, 12, 31),
            Provider = provider,
            ServiceName = serviceName,
            ServiceCategory = serviceCategory,
            ResourceId = $"res-{Guid.NewGuid():N}",
            ResourceName = "node-01",
            ResourceType = "m6i.xlarge",
            Region = "us-east-1",
            UsageQuantity = 720m,
            UsageUnit = "Hours",
            BilledCost = billedCost,
            EffectiveCost = effectiveCost,
            Currency = "USD"
        };

    [Fact]
    public void Analyze_MixedCommittedAndOnDemandSpend_ComputesCoverageAndSavings()
    {
        var cc = CreateCostCenter("CC-CORE", "Core Platform");
        var items = new[]
        {
            // Covered by commitment: Billed $1000, Effective $700 => $300 discount realized
            CreateLineItem(cc.Id, "AWS", "Amazon EC2", "Compute", 1000m, 700m),
            // On-demand: Billed $500, Effective $500 => $0 discount
            CreateLineItem(cc.Id, "AWS", "Amazon EC2", "Compute", 500m, 500m)
        };

        var commitments = new[]
        {
            new CommitmentAllocation("AWS", "Compute", "CC-CORE", CommittedMonthlyUsd: 800m)
        };

        var report = _analyzer.Analyze([cc], items, commitments);

        Assert.Equal(1200.00m, report.TotalEligibleEffectiveSpendUsd);
        Assert.Equal(700.00m, report.CommittedSpendUsd);
        Assert.Equal(500.00m, report.OnDemandSpendUsd);
        Assert.Equal(800.00m, report.TotalCommittedCapacityUsd);
        Assert.Equal(100.00m, report.TotalCommitmentWasteUsd);
        // Coverage = 700 / 1200 * 100 = 58.33%
        Assert.Equal(58.33m, report.OverallCoveragePct);
        // Utilization = 700 / 800 * 100 = 87.50%
        Assert.Equal(87.50m, report.OverallUtilizationPct);

        var entry = Assert.Single(report.Breakdown);
        Assert.Equal("AWS", entry.Provider);
        Assert.Equal("Compute", entry.ServiceCategory);
        Assert.Equal("CC-CORE", entry.CostCenterCode);
        Assert.Equal(100.00m, entry.UnusedCommitmentUsd);
        Assert.Equal(300.00m, entry.RealizedDiscountUsd);
    }

    [Fact]
    public void Analyze_LowUtilizationWithUnderCoveredPeer_GeneratesReallocationRecommendation()
    {
        var ccOverCommitted = CreateCostCenter("CC-LEGACY", "Legacy Apps");
        var ccUnderCovered = CreateCostCenter("CC-AI", "AI Workloads");

        var items = new[]
        {
            // CC-LEGACY uses only $400 of $1000 commitment -> 40% utilization, $600 waste
            CreateLineItem(ccOverCommitted.Id, "AWS", "Amazon EC2", "Compute", 500m, 400m),
            // CC-AI has $1200 on-demand compute -> 0% coverage
            CreateLineItem(ccUnderCovered.Id, "AWS", "Amazon EC2", "Compute", 1200m, 1200m)
        };

        var commitments = new[]
        {
            new CommitmentAllocation("AWS", "Compute", "CC-LEGACY", CommittedMonthlyUsd: 1000m)
        };

        var report = _analyzer.Analyze([ccOverCommitted, ccUnderCovered], items, commitments);

        Assert.Equal(600.00m, report.TotalCommitmentWasteUsd);
        var rec = Assert.Single(report.ReallocationRecommendations);
        Assert.Equal("AWS", rec.Provider);
        Assert.Equal("Compute", rec.ServiceCategory);
        Assert.Equal("CC-LEGACY", rec.SourceCostCenterCode);
        Assert.Equal("CC-AI", rec.TargetCostCenterCode);
        Assert.Equal(600.00m, rec.ReallocatableMonthlyUsd);
        Assert.Contains("Reallocate", rec.ActionSummary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Analyze_WithoutExplicitCommitments_InfersBaselineAndFlagsOnDemandOpportunity()
    {
        var cc = CreateCostCenter("CC-DATA", "Data Platform");
        var items = new[]
        {
            CreateLineItem(cc.Id, "GCP", "Compute Engine", "Compute", 2000m, 2000m)
        };

        var report = _analyzer.Analyze([cc], items);

        Assert.Equal(2000.00m, report.TotalEligibleEffectiveSpendUsd);
        Assert.Equal(0.00m, report.OverallCoveragePct);
        Assert.Equal(0.00m, report.TotalCommitmentWasteUsd);
        var entry = Assert.Single(report.Breakdown);
        Assert.Equal("PurchaseSavingsPlan", entry.RecommendedAction);
        Assert.Equal(400.00m, entry.EstimatedMonthlySavingsOpportunityUsd); // 20% conservative Savings Plan discount
    }

    [Fact]
    public void Analyze_EmptyInputs_ReturnsZeroReport()
    {
        var report = _analyzer.Analyze([], []);

        Assert.Equal(0m, report.TotalEligibleEffectiveSpendUsd);
        Assert.Equal(0m, report.OverallCoveragePct);
        Assert.Equal(0m, report.OverallUtilizationPct);
        Assert.Equal(0m, report.TotalCommitmentWasteUsd);
        Assert.Empty(report.Breakdown);
        Assert.Empty(report.ReallocationRecommendations);
    }
}
