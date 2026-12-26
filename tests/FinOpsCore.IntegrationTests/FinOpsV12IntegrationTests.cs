using System.Net;
using System.Net.Http.Json;
using FinOpsCore.Api.Controllers;
using FinOpsCore.Application.DTOs;
using FinOpsCore.Application.Services;
using FinOpsCore.Domain.Services;

namespace FinOpsCore.IntegrationTests;

public sealed class FinOpsV12IntegrationTests(FinOpsWebApplicationFactory factory)
    : IClassFixture<FinOpsWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CommitmentsUtilization_GetAndEvaluate_ReturnsCoverageWasteAndReallocation()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,acc-v12-1,aws-legacy,CC-V12-LEG,Legacy Apps,2026-12-01,2026-12-31,Amazon EC2,Compute,i-v12-leg-1,legacy-1,m6i.xlarge,us-east-1,720,Hours,500.00,400.00,USD,40.0,true
            AWS,acc-v12-2,aws-ai,CC-V12-AI,AI Workloads,2026-12-01,2026-12-31,Amazon EC2,Compute,i-v12-ai-1,ai-1,p4d.24xlarge,us-east-1,720,Hours,1200.00,1200.00,USD,65.0,true
            """;

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest("v12-commit-batch-001", csv, null));
        importResp.EnsureSuccessStatusCode();

        var getResp = await _client.GetAsync("/api/v1/commitments/utilization?provider=AWS");
        getResp.EnsureSuccessStatusCode();
        var baseline = await getResp.Content.ReadFromJsonAsync<CommitmentUtilizationReport>();
        Assert.NotNull(baseline);
        Assert.True(baseline!.TotalEligibleEffectiveSpendUsd >= 1600m);

        var evalReq = new CommitmentUtilizationEvaluateRequest(
            Provider: "AWS",
            CostCenterCode: null,
            Commitments:
            [
                new CommitmentAllocation("AWS", "Compute", "CC-V12-LEG", 1000m)
            ]);

        var evalResp = await _client.PostAsJsonAsync("/api/v1/commitments/utilization/evaluate", evalReq);
        evalResp.EnsureSuccessStatusCode();
        var evaluated = await evalResp.Content.ReadFromJsonAsync<CommitmentUtilizationReport>();

        Assert.NotNull(evaluated);
        Assert.Equal(600.00m, evaluated!.TotalCommitmentWasteUsd);
        Assert.Contains(evaluated.ReallocationRecommendations, r =>
            r.SourceCostCenterCode == "CC-V12-LEG" &&
            r.TargetCostCenterCode == "CC-V12-AI" &&
            r.ReallocatableMonthlyUsd == 600.00m);
    }

    [Fact]
    public async Task BudgetBurnRateSimulation_ReturnsConfidenceIntervalAndThresholdAlerts()
    {
        var budgetResp = await _client.PostAsJsonAsync("/api/v1/budgets", new CreateBudgetRequest(
            "CC-V12-BURN", "Burn Rate Team", 2026, 11, 1000m, 80m, 100m));
        budgetResp.EnsureSuccessStatusCode();

        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,acc-burn-1,aws-burn,CC-V12-BURN,Burn Rate Team,2026-11-01,2026-11-01,Amazon EC2,Compute,i-burn-1,node-1,m6i.large,us-east-1,24,Hours,100.00,100.00,USD,50.0,true
            AWS,acc-burn-1,aws-burn,CC-V12-BURN,Burn Rate Team,2026-11-02,2026-11-02,Amazon EC2,Compute,i-burn-2,node-2,m6i.large,us-east-1,24,Hours,100.00,100.00,USD,50.0,true
            AWS,acc-burn-1,aws-burn,CC-V12-BURN,Burn Rate Team,2026-11-03,2026-11-03,Amazon EC2,Compute,i-burn-3,node-3,m6i.large,us-east-1,24,Hours,100.00,100.00,USD,50.0,true
            AWS,acc-burn-1,aws-burn,CC-V12-BURN,Burn Rate Team,2026-11-04,2026-11-04,Amazon EC2,Compute,i-burn-4,node-4,m6i.large,us-east-1,24,Hours,100.00,100.00,USD,50.0,true
            AWS,acc-burn-1,aws-burn,CC-V12-BURN,Burn Rate Team,2026-11-05,2026-11-05,Amazon EC2,Compute,i-burn-5,node-5,m6i.large,us-east-1,24,Hours,100.00,100.00,USD,50.0,true
            """;

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest("v12-burn-batch-001", csv, null));
        importResp.EnsureSuccessStatusCode();

        var simResp = await _client.GetAsync("/api/v1/budgets/burn-rate-simulation?year=2026&month=11&costCenterCode=CC-V12-BURN&elapsedDays=5");
        simResp.EnsureSuccessStatusCode();
        var simulations = await simResp.Content.ReadFromJsonAsync<List<BudgetBurnRateSimulationResult>>();

        Assert.NotNull(simulations);
        var sim = Assert.Single(simulations!);
        Assert.Equal("CC-V12-BURN", sim.CostCenterCode);
        Assert.Equal(500.00m, sim.MonthToDateSpendUsd);
        Assert.Equal(3000.00m, sim.ProjectedMonthEndSpendUsd);
        Assert.Equal("Critical", sim.SimulatedGovernanceStatus);
        Assert.Equal(3, sim.SimulatedAlerts.Count);
        Assert.All(sim.SimulatedAlerts, a => Assert.True(a.TriggeredByProjection));
    }

    [Fact]
    public async Task AuditBundleExport_JsonAndCsv_FilteredByCostCenterAndCurrency_ShareDeterministicChecksum()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,acc-aud-1,aws-audit,CC-V12-AUD,Audit Team,2026-12-01,2026-12-01,Amazon EC2,Compute,i-aud-2,aud-2,m6i.large,us-east-1,24,Hours,100.00,80.00,USD,50.0,true
            GCP,acc-aud-2,gcp-audit,CC-V12-AUD,Audit Team,2026-12-02,2026-12-02,Cloud Storage,Storage,st-aud-1,aud-1,Standard,us-central1,100,GB-Month,50.00,50.00,USD,,true
            """;

        var importResp = await _client.PostAsJsonAsync(
            "/api/v1/billing/import",
            new BillingImportRequest("v12-audit-batch-001", csv, null));
        importResp.EnsureSuccessStatusCode();

        var jsonResp = await _client.GetAsync("/api/v1/costs/export/audit-bundle?format=json&costCenterCode=CC-V12-AUD&currency=MXN");
        jsonResp.EnsureSuccessStatusCode();
        var jsonHeaderChecksum = Assert.Single(jsonResp.Headers.GetValues(AuditExportController.ChecksumHeaderName));
        var bundle = await jsonResp.Content.ReadFromJsonAsync<FocusAuditBundleDto>();

        Assert.NotNull(bundle);
        Assert.Equal("FOCUS-1.0", bundle!.SchemaVersion);
        Assert.Equal("MXN", bundle.Currency);
        Assert.Equal(2, bundle.RecordCount);
        // 150 USD / 0.05 = 3000 MXN; 130 USD / 0.05 = 2600 MXN
        Assert.Equal(3000.0000m, bundle.TotalBilledCost);
        Assert.Equal(2600.0000m, bundle.TotalEffectiveCost);
        Assert.Equal(jsonHeaderChecksum, bundle.ChecksumSha256);

        var csvResp = await _client.GetAsync("/api/v1/costs/export/audit-bundle?format=csv&costCenterCode=CC-V12-AUD&currency=MXN");
        csvResp.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", csvResp.Content.Headers.ContentType?.MediaType);
        var csvHeaderChecksum = Assert.Single(csvResp.Headers.GetValues(AuditExportController.ChecksumHeaderName));
        var exportedCsv = await csvResp.Content.ReadAsStringAsync();

        Assert.Equal(bundle.ChecksumSha256, csvHeaderChecksum);
        Assert.Contains("MXN", exportedCsv);
        Assert.Contains("i-aud-2", exportedCsv);
        Assert.Contains("st-aud-1", exportedCsv);
    }

    [Fact]
    public async Task AuditBundleExport_InvalidFormatOrCurrency_ReturnsProblemDetails400()
    {
        var badFormatResp = await _client.GetAsync("/api/v1/costs/export/audit-bundle?format=xml");
        Assert.Equal(HttpStatusCode.BadRequest, badFormatResp.StatusCode);

        var badCurrencyResp = await _client.GetAsync("/api/v1/costs/export/audit-bundle?format=json&currency=JPY");
        Assert.Equal(HttpStatusCode.BadRequest, badCurrencyResp.StatusCode);
    }
}
