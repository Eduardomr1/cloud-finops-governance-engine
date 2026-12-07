using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.UnitTests;

public sealed class IdleResourceAnalyzerTests
{
    private readonly IdleResourceAnalyzer _sut = new();

    [Fact]
    public void Analyze_DetectsUnattachedVolume_UnderutilizedCompute_AndUnassignedIp()
    {
        var accountId = Guid.NewGuid();
        var ccId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        var start = new DateOnly(2026, 12, 1);
        var end = new DateOnly(2026, 12, 31);

        var items = new List<CostLineItem>
        {
            new()
            {
                ImportBatchId = batchId, CloudAccountId = accountId, CostCenterId = ccId,
                BillingPeriodStart = start, BillingPeriodEnd = end,
                Provider = "AWS", ServiceName = "Amazon EBS", ServiceCategory = "Storage",
                ResourceId = "vol-orphan-1", ResourceName = "orphan-vol", ResourceType = "gp3-2TB",
                Region = "us-east-1", UsageQuantity = 2000, UsageUnit = "GB-Month",
                BilledCost = 680m, EffectiveCost = 680m, IsAttached = false
            },
            new()
            {
                ImportBatchId = batchId, CloudAccountId = accountId, CostCenterId = ccId,
                BillingPeriodStart = start, BillingPeriodEnd = end,
                Provider = "GCP", ServiceName = "Compute Engine", ServiceCategory = "Compute",
                ResourceId = "vm-idle-1", ResourceName = "ml-idle", ResourceType = "n1-standard-16",
                Region = "us-central1", UsageQuantity = 720, UsageUnit = "Hours",
                BilledCost = 1000m, EffectiveCost = 1000m, AvgCpuUtilizationPct = 4.5m, IsAttached = true
            },
            new()
            {
                ImportBatchId = batchId, CloudAccountId = accountId, CostCenterId = ccId,
                BillingPeriodStart = start, BillingPeriodEnd = end,
                Provider = "Azure", ServiceName = "Azure Virtual Network", ServiceCategory = "Networking",
                ResourceId = "pip-unused-1", ResourceName = "unused-pip", ResourceType = "PublicIP",
                Region = "eastus2", UsageQuantity = 720, UsageUnit = "Hours",
                BilledCost = 120m, EffectiveCost = 120m, IsAttached = false
            },
            new()
            {
                ImportBatchId = batchId, CloudAccountId = accountId, CostCenterId = ccId,
                BillingPeriodStart = start, BillingPeriodEnd = end,
                Provider = "AWS", ServiceName = "Amazon EC2", ServiceCategory = "Compute",
                ResourceId = "i-healthy-1", ResourceName = "api-node", ResourceType = "m6i.large",
                Region = "us-east-1", UsageQuantity = 720, UsageUnit = "Hours",
                BilledCost = 400m, EffectiveCost = 400m, AvgCpuUtilizationPct = 55.0m, IsAttached = true
            }
        };

        var recs = _sut.Analyze(items);

        Assert.Equal(3, recs.Count);
        Assert.Contains(recs, r => r.Category == RecommendationCategory.UnattachedVolume && r.EstimatedMonthlySavingsUsd == 680m && r.EstimatedAnnualSavingsUsd == 8160m);
        Assert.Contains(recs, r => r.Category == RecommendationCategory.UnderutilizedCompute && r.EstimatedMonthlySavingsUsd == 500m && r.EstimatedAnnualSavingsUsd == 6000m);
        Assert.Contains(recs, r => r.Category == RecommendationCategory.UnassignedIp && r.EstimatedMonthlySavingsUsd == 120m && r.EstimatedAnnualSavingsUsd == 1440m);
    }
}
