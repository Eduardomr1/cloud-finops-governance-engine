using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;

namespace FinOpsCore.Infrastructure.Connectors;

/// <summary>
/// Adapter for AWS Cost and Usage Reports (CUR) normalized into FOCUS records.
/// </summary>
public sealed class AwsCurConnector : ICloudBillingConnector
{
    public string Provider => "AWS";

    public Task<IReadOnlyList<FocusBillingRecordInput>> FetchLatestRecordsAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var periodStart = new DateOnly(today.Year, today.Month, 1);

        IReadOnlyList<FocusBillingRecordInput> records =
        [
            new(
                Provider: Provider,
                ExternalAccountId: "111122223333",
                AccountName: "aws-prod-platform",
                CostCenterCode: "CC-PLATFORM",
                CostCenterName: "Core Platform Engineering",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Amazon EC2",
                ServiceCategory: "Compute",
                ResourceId: "arn:aws:ec2:us-east-1:111122223333:instance/i-0a1b2c3d4e5f60001",
                ResourceName: "api-gateway-node-01",
                ResourceType: "c6i.2xlarge",
                Region: "us-east-1",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 244.80m,
                EffectiveCost: 218.40m,
                Currency: "USD",
                AvgCpuUtilizationPct: 48.5m,
                IsAttached: true),
            new(
                Provider: Provider,
                ExternalAccountId: "111122223333",
                AccountName: "aws-prod-platform",
                CostCenterCode: "CC-PLATFORM",
                CostCenterName: "Core Platform Engineering",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Amazon EBS",
                ServiceCategory: "Storage",
                ResourceId: "arn:aws:ec2:us-east-1:111122223333:volume/vol-09988776655443322",
                ResourceName: "legacy-snapshot-staging-vol",
                ResourceType: "gp3-volume",
                Region: "us-east-1",
                UsageQuantity: 1000m,
                UsageUnit: "GB-Month",
                BilledCost: 80.00m,
                EffectiveCost: 80.00m,
                Currency: "USD",
                AvgCpuUtilizationPct: null,
                IsAttached: false),
            new(
                Provider: Provider,
                ExternalAccountId: "444455556666",
                AccountName: "aws-data-analytics",
                CostCenterCode: "CC-DATA",
                CostCenterName: "Data & AI Platform",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Amazon RDS",
                ServiceCategory: "Database",
                ResourceId: "arn:aws:rds:us-west-2:444455556666:db:finops-analytics-pg",
                ResourceName: "finops-analytics-pg",
                ResourceType: "db.r6g.xlarge",
                Region: "us-west-2",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 392.00m,
                EffectiveCost: 352.80m,
                Currency: "USD",
                AvgCpuUtilizationPct: 62.0m,
                IsAttached: true)
        ];

        return Task.FromResult(records);
    }
}
