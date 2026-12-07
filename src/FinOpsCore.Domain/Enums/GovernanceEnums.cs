namespace FinOpsCore.Domain.Enums;

public enum RecommendationCategory
{
    UnattachedVolume = 1,
    UnderutilizedCompute = 2,
    UnassignedIp = 3
}

public enum RecommendationStatus
{
    Pending = 1,
    Applied = 2,
    Dismissed = 3
}

public enum AlertSeverity
{
    Warning = 1,
    Breach = 2
}

public enum BudgetGovernanceStatus
{
    Healthy = 1,
    Warning = 2,
    Breach = 3
}
