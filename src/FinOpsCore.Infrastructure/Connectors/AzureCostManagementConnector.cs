using FinOpsCore.Application.Abstractions;
using FinOpsCore.Application.DTOs;

namespace FinOpsCore.Infrastructure.Connectors;

/// <summary>
/// Adapter for Azure Cost Management exports normalized into FOCUS records.
/// </summary>
public sealed class AzureCostManagementConnector : ICloudBillingConnector
{
    public string Provider => "Azure";

    public Task<IReadOnlyList<FocusBillingRecordInput>> FetchLatestRecordsAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var periodStart = new DateOnly(today.Year, today.Month, 1);

        IReadOnlyList<FocusBillingRecordInput> records =
        [
            new(
                Provider: Provider,
                ExternalAccountId: "sub-8f2a4c1e-9001-4a7b-8c12-001122334455",
                AccountName: "az-prod-enterprise",
                CostCenterCode: "CC-PLATFORM",
                CostCenterName: "Core Platform Engineering",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Azure Kubernetes Service",
                ServiceCategory: "Compute",
                ResourceId: "/subscriptions/sub-8f2a4c1e/resourceGroups/rg-prod/providers/Microsoft.Compute/virtualMachineScaleSets/aks-agentpool-01",
                ResourceName: "aks-agentpool-01",
                ResourceType: "Standard_D8s_v5",
                Region: "eastus2",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 276.48m,
                EffectiveCost: 248.83m,
                Currency: "USD",
                AvgCpuUtilizationPct: 54.2m,
                IsAttached: true),
            new(
                Provider: Provider,
                ExternalAccountId: "sub-8f2a4c1e-9001-4a7b-8c12-001122334455",
                AccountName: "az-prod-enterprise",
                CostCenterCode: "CC-SEC",
                CostCenterName: "Cloud Security & Compliance",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Azure Virtual Machines",
                ServiceCategory: "Compute",
                ResourceId: "/subscriptions/sub-8f2a4c1e/resourceGroups/rg-sec/providers/Microsoft.Compute/virtualMachines/vm-siem-collector-idle",
                ResourceName: "vm-siem-collector-idle",
                ResourceType: "Standard_D4s_v5",
                Region: "eastus2",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 138.24m,
                EffectiveCost: 138.24m,
                Currency: "USD",
                AvgCpuUtilizationPct: 3.8m,
                IsAttached: true),
            new(
                Provider: Provider,
                ExternalAccountId: "sub-3d9e1b2a-9002-4c8d-9f01-667788990011",
                AccountName: "az-data-lake",
                CostCenterCode: "CC-DATA",
                CostCenterName: "Data & AI Platform",
                BillingPeriodStart: periodStart,
                BillingPeriodEnd: today,
                ServiceName: "Azure SQL Database",
                ServiceCategory: "Database",
                ResourceId: "/subscriptions/sub-3d9e1b2a/resourceGroups/rg-data/providers/Microsoft.Sql/servers/sql-finops-prod/databases/finopscore",
                ResourceName: "sql-finops-prod/finopscore",
                ResourceType: "GP_Gen5_8",
                Region: "westeurope",
                UsageQuantity: 720m,
                UsageUnit: "Hours",
                BilledCost: 485.00m,
                EffectiveCost: 436.50m,
                Currency: "USD",
                AvgCpuUtilizationPct: 41.0m,
                IsAttached: true)
        ];

        return Task.FromResult(records);
    }
}
