using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;

namespace FinOpsCore.Infrastructure.Connectors;

/// <summary>
/// Adapter for GCP BigQuery billing exports normalized into FOCUS records.
/// </summary>
public sealed class GcpBigQueryConnector : ICloudBillingConnector
{
    public string Provider => "GCP";

    public Task<IReadOnlyList<FocusBillingRecordInput>> FetchLatestRecordsAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var periodStart = new DateOnly(today.Year, today.Month, 1);

        IReadOnlyList<FocusBillingRecordInput> records =
        [
            new(
                Provider: Provider,
                ExternalAccountId: "proj-finops-data-prod",
                AccountName: "gcp-data-analytics-prod",
                CostCenterCode: "CC-DATA",
                CostCenterName: "Data & AI Platform",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "BigQuery",
                ServiceCategory: "Analytics",
                ResourceId: "//bigquery.googleapis.com/projects/proj-finops-data-prod/datasets/cur_focus_export",
                ResourceName: "cur_focus_export",
                ResourceType: "BigQuery-Slots",
                Region: "us-central1",
                UsageQuantity: 42.5m,
                UsageUnit: "TB-Processed",
                BilledCost: 265.63m,
                EffectiveCost: 239.06m,
                Currency: "USD",
                AvgCpuUtilizationPct: null,
                IsAttached: true),
            new(
                Provider: Provider,
                ExternalAccountId: "proj-finops-ml-prod",
                AccountName: "gcp-ml-inference",
                CostCenterCode: "CC-DATA",
                CostCenterName: "Data & AI Platform",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Compute Engine",
                ServiceCategory: "Compute",
                ResourceId: "//compute.googleapis.com/projects/proj-finops-ml-prod/zones/us-central1-a/instances/gce-batch-worker-04",
                ResourceName: "gce-batch-worker-04",
                ResourceType: "n2-standard-8",
                Region: "us-central1",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 221.76m,
                EffectiveCost: 199.58m,
                Currency: "USD",
                AvgCpuUtilizationPct: 68.4m,
                IsAttached: true),
            new(
                Provider: Provider,
                ExternalAccountId: "proj-finops-net-prod",
                AccountName: "gcp-shared-networking",
                CostCenterCode: "CC-PLATFORM",
                CostCenterName: "Core Platform Engineering",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "VPC Network",
                ServiceCategory: "Networking",
                ResourceId: "//compute.googleapis.com/projects/proj-finops-net-prod/regions/us-central1/addresses/static-ip-unused-02",
                ResourceName: "static-ip-unused-02",
                ResourceType: "Static-External-IP",
                Region: "us-central1",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 7.20m,
                EffectiveCost: 7.20m,
                Currency: "USD",
                AvgCpuUtilizationPct: null,
                IsAttached: false)
        ];

        return Task.FromResult(records);
    }
}
