using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Domain.Services;

public sealed record CommitmentAllocation(
    string Provider,
    string ServiceCategory,
    string CostCenterCode,
    decimal CommittedMonthlyUsd);

public sealed record CommitmentBreakdownItem(
    string Provider,
    string ServiceCategory,
    string CostCenterCode,
    string CostCenterName,
    decimal EligibleEffectiveSpendUsd,
    decimal CommittedSpendUsd,
    decimal OnDemandSpendUsd,
    decimal CommittedCapacityUsd,
    decimal UnusedCommitmentUsd,
    decimal RealizedDiscountUsd,
    decimal CoveragePct,
    decimal UtilizationPct,
    string RecommendedAction,
    decimal EstimatedMonthlySavingsOpportunityUsd);

public sealed record CommitmentReallocationRecommendation(
    string Provider,
    string ServiceCategory,
    string SourceCostCenterCode,
    string TargetCostCenterCode,
    decimal ReallocatableMonthlyUsd,
    string ActionSummary);

public sealed record CommitmentUtilizationReport(
    decimal TotalEligibleEffectiveSpendUsd,
    decimal CommittedSpendUsd,
    decimal OnDemandSpendUsd,
    decimal TotalCommittedCapacityUsd,
    decimal TotalCommitmentWasteUsd,
    decimal TotalRealizedDiscountUsd,
    decimal OverallCoveragePct,
    decimal OverallUtilizationPct,
    IReadOnlyList<CommitmentBreakdownItem> Breakdown,
    IReadOnlyList<CommitmentReallocationRecommendation> ReallocationRecommendations);

/// <summary>
/// Evaluates Reserved Instance and Savings Plan commitment coverage, utilization,
/// unused commitment waste, and cross-cost-center reallocation opportunities.
/// </summary>
public sealed class CommitmentUtilizationAnalyzer
{
    public const decimal ConservativeSavingsPlanDiscountRate = 0.20m;
    public const decimal LowUtilizationThresholdPct = 80.0m;
    public const decimal LowCoverageThresholdPct = 70.0m;

    private static readonly HashSet<string> EligibleCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Compute",
        "Databases",
        "Database",
        "Analytics",
        "Containers",
        "AI",
        "AI/ML"
    };

    public CommitmentUtilizationReport Analyze(
        IEnumerable<CostCenter> costCenters,
        IEnumerable<CostLineItem> lineItems,
        IEnumerable<CommitmentAllocation>? commitments = null)
    {
        ArgumentNullException.ThrowIfNull(costCenters);
        ArgumentNullException.ThrowIfNull(lineItems);

        var costCenterById = costCenters.ToDictionary(c => c.Id);
        var costCenterByCode = costCenters.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

        var commitmentMap = (commitments ?? [])
            .Where(c => c.CommittedMonthlyUsd > 0m)
            .GroupBy(
                c => (
                    Provider: c.Provider.Trim(),
                    Category: c.ServiceCategory.Trim(),
                    CostCenterCode: c.CostCenterCode.Trim()),
                GroupKeyComparer.Instance)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(x => x.CommittedMonthlyUsd),
                GroupKeyComparer.Instance);

        var eligibleItems = lineItems
            .Where(item =>
                item.EffectiveCost > 0m &&
                (EligibleCategories.Contains(item.ServiceCategory) || item.EffectiveCost < item.BilledCost))
            .ToList();

        var grouped = eligibleItems
            .GroupBy(
                item =>
                {
                    var ccCode = costCenterById.TryGetValue(item.CostCenterId, out var cc)
                        ? cc.Code
                        : "UNASSIGNED";
                    return (
                        Provider: item.Provider.Trim(),
                        Category: item.ServiceCategory.Trim(),
                        CostCenterCode: ccCode);
                },
                GroupKeyComparer.Instance)
            .ToDictionary(g => g.Key, g => g.ToList(), GroupKeyComparer.Instance);

        var allKeys = new HashSet<(string Provider, string Category, string CostCenterCode)>(
            grouped.Keys,
            GroupKeyComparer.Instance);
        foreach (var key in commitmentMap.Keys)
            allKeys.Add(key);

        var breakdown = new List<CommitmentBreakdownItem>();

        foreach (var key in allKeys)
        {
            var items = grouped.GetValueOrDefault(key, []);
            var ccName = costCenterByCode.TryGetValue(key.CostCenterCode, out var cc)
                ? cc.Name
                : key.CostCenterCode;

            decimal committedSpend = 0m;
            decimal onDemandSpend = 0m;
            decimal realizedDiscount = 0m;

            foreach (var item in items)
            {
                if (item.EffectiveCost < item.BilledCost)
                {
                    committedSpend += item.EffectiveCost;
                    realizedDiscount += item.BilledCost - item.EffectiveCost;
                }
                else
                {
                    onDemandSpend += item.EffectiveCost;
                }
            }

            var eligibleSpend = committedSpend + onDemandSpend;
            var hasExplicitCommitment = commitmentMap.TryGetValue(key, out var explicitCapacity);
            var committedCapacity = hasExplicitCommitment ? explicitCapacity : committedSpend;
            var unusedCommitment = Math.Max(0m, committedCapacity - committedSpend);

            var coveragePct = eligibleSpend > 0m
                ? Round2((committedSpend / eligibleSpend) * 100m)
                : 0m;

            var utilizationPct = committedCapacity > 0m
                ? Round2((Math.Min(committedSpend, committedCapacity) / committedCapacity) * 100m)
                : 0m;

            string recommendedAction;
            decimal opportunityUsd;
            if (unusedCommitment > 0m && utilizationPct < LowUtilizationThresholdPct)
            {
                recommendedAction = "ReallocateCommitment";
                opportunityUsd = Round2(unusedCommitment);
            }
            else if (onDemandSpend > 0m && coveragePct < LowCoverageThresholdPct)
            {
                recommendedAction = "PurchaseSavingsPlan";
                opportunityUsd = Round2(onDemandSpend * ConservativeSavingsPlanDiscountRate);
            }
            else
            {
                recommendedAction = "Optimal";
                opportunityUsd = 0m;
            }

            breakdown.Add(new CommitmentBreakdownItem(
                key.Provider,
                key.Category,
                key.CostCenterCode,
                ccName,
                Round2(eligibleSpend),
                Round2(committedSpend),
                Round2(onDemandSpend),
                Round2(committedCapacity),
                Round2(unusedCommitment),
                Round2(realizedDiscount),
                coveragePct,
                utilizationPct,
                recommendedAction,
                opportunityUsd));
        }

        var orderedBreakdown = breakdown
            .OrderByDescending(x => x.UnusedCommitmentUsd)
            .ThenByDescending(x => x.OnDemandSpendUsd)
            .ThenBy(x => x.Provider, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.CostCenterCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var reallocations = BuildReallocations(orderedBreakdown);

        var totalEligible = Round2(orderedBreakdown.Sum(x => x.EligibleEffectiveSpendUsd));
        var totalCommittedSpend = Round2(orderedBreakdown.Sum(x => x.CommittedSpendUsd));
        var totalOnDemand = Round2(orderedBreakdown.Sum(x => x.OnDemandSpendUsd));
        var totalCapacity = Round2(orderedBreakdown.Sum(x => x.CommittedCapacityUsd));
        var totalWaste = Round2(orderedBreakdown.Sum(x => x.UnusedCommitmentUsd));
        var totalDiscount = Round2(orderedBreakdown.Sum(x => x.RealizedDiscountUsd));

        var overallCoveragePct = totalEligible > 0m
            ? Round2((totalCommittedSpend / totalEligible) * 100m)
            : 0m;

        var overallUtilizationPct = totalCapacity > 0m
            ? Round2((Math.Min(totalCommittedSpend, totalCapacity) / totalCapacity) * 100m)
            : 0m;

        return new CommitmentUtilizationReport(
            totalEligible,
            totalCommittedSpend,
            totalOnDemand,
            totalCapacity,
            totalWaste,
            totalDiscount,
            overallCoveragePct,
            overallUtilizationPct,
            orderedBreakdown,
            reallocations);
    }

    private static IReadOnlyList<CommitmentReallocationRecommendation> BuildReallocations(
        IReadOnlyList<CommitmentBreakdownItem> breakdown)
    {
        var recommendations = new List<CommitmentReallocationRecommendation>();

        var providerCategoryGroups = breakdown.GroupBy(
            x => (x.Provider, Category: x.ServiceCategory),
            ProviderCategoryComparer.Instance);

        foreach (var group in providerCategoryGroups)
        {
            var donors = group
                .Where(x => x.UnusedCommitmentUsd > 0m)
                .OrderByDescending(x => x.UnusedCommitmentUsd)
                .Select(x => (x.CostCenterCode, Remaining: x.UnusedCommitmentUsd))
                .ToList();

            var recipients = group
                .Where(x => x.OnDemandSpendUsd > 0m)
                .OrderByDescending(x => x.OnDemandSpendUsd)
                .Select(x => (x.CostCenterCode, Remaining: x.OnDemandSpendUsd))
                .ToList();

            for (var d = 0; d < donors.Count; d++)
            {
                var donor = donors[d];
                for (var r = 0; r < recipients.Count && donor.Remaining > 0m; r++)
                {
                    var recipient = recipients[r];
                    if (recipient.Remaining <= 0m ||
                        string.Equals(donor.CostCenterCode, recipient.CostCenterCode, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var transfer = Round2(Math.Min(donor.Remaining, recipient.Remaining));
                    if (transfer <= 0m)
                        continue;

                    recommendations.Add(new CommitmentReallocationRecommendation(
                        group.Key.Provider,
                        group.Key.Category,
                        donor.CostCenterCode,
                        recipient.CostCenterCode,
                        transfer,
                        $"Reallocate ${transfer:F2}/mo of unused {group.Key.Provider} {group.Key.Category} commitment from {donor.CostCenterCode} to {recipient.CostCenterCode}."));

                    donor.Remaining -= transfer;
                    recipient.Remaining -= transfer;
                    recipients[r] = recipient;
                }
                donors[d] = donor;
            }
        }

        return recommendations
            .OrderByDescending(r => r.ReallocatableMonthlyUsd)
            .ToList();
    }

    private static decimal Round2(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private sealed class GroupKeyComparer : IEqualityComparer<(string Provider, string Category, string CostCenterCode)>
    {
        public static readonly GroupKeyComparer Instance = new();

        public bool Equals(
            (string Provider, string Category, string CostCenterCode) x,
            (string Provider, string Category, string CostCenterCode) y) =>
            string.Equals(x.Provider, y.Provider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.Category, y.Category, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.CostCenterCode, y.CostCenterCode, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Provider, string Category, string CostCenterCode) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Provider),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Category),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.CostCenterCode));
    }

    private sealed class ProviderCategoryComparer : IEqualityComparer<(string Provider, string Category)>
    {
        public static readonly ProviderCategoryComparer Instance = new();

        public bool Equals((string Provider, string Category) x, (string Provider, string Category) y) =>
            string.Equals(x.Provider, y.Provider, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.Category, y.Category, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Provider, string Category) obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Provider),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Category));
    }
}
