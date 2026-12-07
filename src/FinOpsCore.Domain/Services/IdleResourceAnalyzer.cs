using FinOpsCore.Domain.Entities;
using FinOpsCore.Domain.Enums;

namespace FinOpsCore.Domain.Services;

/// <summary>
/// Analyzes normalized FOCUS cost line items for idle or orphaned cloud resources
/// and generates actionable FinOps optimization recommendations.
/// </summary>
public sealed class IdleResourceAnalyzer
{
    public const decimal UnderutilizedCpuThresholdPct = 10.0m;

    public IReadOnlyList<OptimizationRecommendation> Analyze(IEnumerable<CostLineItem> lineItems)
    {
        ArgumentNullException.ThrowIfNull(lineItems);

        var recommendations = new List<OptimizationRecommendation>();
        var seenResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in lineItems)
        {
            if (item.EffectiveCost <= 0m || !seenResources.Add(item.ResourceId))
                continue;

            var rec = EvaluateLineItem(item);
            if (rec is not null)
                recommendations.Add(rec);
        }

        return recommendations;
    }

    private static OptimizationRecommendation? EvaluateLineItem(CostLineItem item)
    {
        if (!item.IsAttached && IsStorageResource(item))
        {
            var monthly = decimal.Round(item.EffectiveCost, 2, MidpointRounding.AwayFromZero);
            return CreateRecommendation(
                item,
                RecommendationCategory.UnattachedVolume,
                $"Delete or snapshot unattached {item.ServiceName} volume",
                $"Storage resource '{item.ResourceName}' ({item.ResourceType}) is unattached.",
                monthly);
        }

        if (!item.IsAttached && IsNetworkingIpResource(item))
        {
            var monthly = decimal.Round(item.EffectiveCost, 2, MidpointRounding.AwayFromZero);
            return CreateRecommendation(
                item,
                RecommendationCategory.UnassignedIp,
                $"Release unassigned {item.Provider} public IP",
                $"Network IP resource '{item.ResourceName}' is not associated with any active workload.",
                monthly);
        }

        if (item.AvgCpuUtilizationPct is < UnderutilizedCpuThresholdPct && IsComputeResource(item))
        {
            var monthly = decimal.Round(item.EffectiveCost * 0.50m, 2, MidpointRounding.AwayFromZero);
            return CreateRecommendation(
                item,
                RecommendationCategory.UnderutilizedCompute,
                $"Rightsize underutilized {item.ServiceName} instance",
                $"Sustained CPU utilization at {item.AvgCpuUtilizationPct:F2}% (<{UnderutilizedCpuThresholdPct:F0}% threshold).",
                monthly);
        }

        return null;
    }

    private static bool IsStorageResource(CostLineItem item) =>
        string.Equals(item.ServiceCategory, "Storage", StringComparison.OrdinalIgnoreCase) ||
        item.ResourceType.Contains("vol", StringComparison.OrdinalIgnoreCase) ||
        item.ResourceType.Contains("disk", StringComparison.OrdinalIgnoreCase) ||
        item.ResourceType.Contains("gp3", StringComparison.OrdinalIgnoreCase);

    private static bool IsNetworkingIpResource(CostLineItem item) =>
        string.Equals(item.ServiceCategory, "Networking", StringComparison.OrdinalIgnoreCase) ||
        item.ResourceType.Contains("IP", StringComparison.OrdinalIgnoreCase);

    private static bool IsComputeResource(CostLineItem item) =>
        string.Equals(item.ServiceCategory, "Compute", StringComparison.OrdinalIgnoreCase);

    private static OptimizationRecommendation CreateRecommendation(
        CostLineItem item,
        RecommendationCategory category,
        string title,
        string rationale,
        decimal monthlySavings) =>
        new()
        {
            CloudAccountId = item.CloudAccountId,
            CostCenterId = item.CostCenterId,
            Provider = item.Provider,
            ResourceId = item.ResourceId,
            ResourceName = item.ResourceName,
            ResourceType = item.ResourceType,
            Category = category,
            Title = title,
            Rationale = rationale,
            EstimatedMonthlySavingsUsd = monthlySavings,
            EstimatedAnnualSavingsUsd = decimal.Round(monthlySavings * 12m, 2, MidpointRounding.AwayFromZero),
            Status = RecommendationStatus.Pending
        };
}
