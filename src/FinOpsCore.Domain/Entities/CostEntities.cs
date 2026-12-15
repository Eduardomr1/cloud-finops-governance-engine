namespace FinOpsCore.Domain.Entities;

public sealed class CostCenter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string OwnerEmail { get; set; }
    public required string Department { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CloudAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Provider { get; set; }
    public required string ExternalAccountId { get; set; }
    public required string AccountName { get; set; }
    public required string Environment { get; set; }
    public Guid CostCenterId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ImportBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string IdempotencyKey { get; set; }
    public required string SourceFormat { get; set; }
    public int RecordCount { get; set; }
    public decimal TotalBilledCost { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CostLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImportBatchId { get; set; }
    public Guid CloudAccountId { get; set; }
    public Guid CostCenterId { get; set; }
    public DateOnly BillingPeriodStart { get; set; }
    public DateOnly BillingPeriodEnd { get; set; }
    public required string Provider { get; set; }
    public required string ServiceName { get; set; }
    public required string ServiceCategory { get; set; }
    public required string ResourceId { get; set; }
    public required string ResourceName { get; set; }
    public required string ResourceType { get; set; }
    public required string Region { get; set; }
    public decimal UsageQuantity { get; set; }
    public required string UsageUnit { get; set; }
    public decimal BilledCost { get; set; }
    public decimal EffectiveCost { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? AvgCpuUtilizationPct { get; set; }
    public bool IsAttached { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ExchangeRate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string CurrencyCode { get; set; }
    public decimal RateToUsd { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
