using FinOpsCore.Domain.Enums;

namespace FinOpsCore.Domain.Entities;

public sealed class Budget
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CostCenterId { get; set; }
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public decimal MonthlyLimitUsd { get; set; }
    public decimal WarningThresholdPct { get; set; } = 80m;
    public decimal BreachThresholdPct { get; set; } = 100m;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BudgetAlert
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BudgetId { get; set; }
    public Guid CostCenterId { get; set; }
    public AlertSeverity Severity { get; set; }
    public decimal ConsumedAmountUsd { get; set; }
    public decimal BudgetLimitUsd { get; set; }
    public decimal UtilizationPct { get; set; }
    public required string Message { get; set; }
    public bool IsAcknowledged { get; set; }
    public DateTime TriggeredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OptimizationRecommendation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CloudAccountId { get; set; }
    public Guid CostCenterId { get; set; }
    public required string Provider { get; set; }
    public required string ResourceId { get; set; }
    public required string ResourceName { get; set; }
    public required string ResourceType { get; set; }
    public RecommendationCategory Category { get; set; }
    public required string Title { get; set; }
    public required string Rationale { get; set; }
    public decimal EstimatedMonthlySavingsUsd { get; set; }
    public decimal EstimatedAnnualSavingsUsd { get; set; }
    public RecommendationStatus Status { get; set; } = RecommendationStatus.Pending;
    public string? AppliedBy { get; set; }
    public DateTime? AppliedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public void Apply(string appliedBy)
    {
        if (string.IsNullOrWhiteSpace(appliedBy))
            throw new ArgumentException("Approver identifier is required.", nameof(appliedBy));

        if (Status == RecommendationStatus.Applied)
            return;

        Status = RecommendationStatus.Applied;
        AppliedBy = appliedBy.Trim();
        AppliedAtUtc = DateTime.UtcNow;
    }

    public void Dismiss(string dismissedBy)
    {
        if (string.IsNullOrWhiteSpace(dismissedBy))
            throw new ArgumentException("Dismisser identifier is required.", nameof(dismissedBy));

        Status = RecommendationStatus.Dismissed;
        AppliedBy = dismissedBy.Trim();
        AppliedAtUtc = DateTime.UtcNow;
    }
}
