using System.Net;
using System.Net.Http.Json;
using FinOpsCore.Application.DTOs;

namespace FinOpsCore.IntegrationTests;

public sealed class FinOpsApiIntegrationTests(FinOpsWebApplicationFactory factory)
    : IClassFixture<FinOpsWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task EndToEnd_BillingImport_Summary_Recommendations_Budgets_And_CsvExport()
    {
        var budgetResp = await _client.PostAsJsonAsync("/api/v1/budgets", new CreateBudgetRequest(
            "CC-PLATFORM", "Core Platform", 2026, 12, 1000m, 80m, 100m));
        budgetResp.EnsureSuccessStatusCode();

        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,109876543210,aws-prod,CC-PLATFORM,Core Platform,2026-12-01,2026-12-31,Amazon EC2,Compute,i-idle-999,worker-999,m6i.2xlarge,us-east-1,720,Hours,800.00,800.00,USD,5.2,true
            Azure,sub-001,az-prod,CC-PLATFORM,Core Platform,2026-12-01,2026-12-31,Azure Disk,Storage,disk-orphan-999,orphan-disk-999,Premium_LRS,eastus2,500,GB-Month,300.00,300.00,USD,,false
            """;

        var importReq = new BillingImportRequest("it-batch-001", csv, null);
        var importResp = await _client.PostAsJsonAsync("/api/v1/billing/import", importReq);
        importResp.EnsureSuccessStatusCode();
        var importResult = await importResp.Content.ReadFromJsonAsync<BillingImportResult>();

        Assert.NotNull(importResult);
        Assert.False(importResult!.WasDuplicate);
        Assert.Equal(2, importResult.RecordsImported);
        Assert.Equal(2, importResult.RecommendationsGenerated);
        Assert.True(importResult.AlertsTriggered >= 1);

        var dupResp = await _client.PostAsJsonAsync("/api/v1/billing/import", importReq);
        dupResp.EnsureSuccessStatusCode();
        var dupResult = await dupResp.Content.ReadFromJsonAsync<BillingImportResult>();
        Assert.True(dupResult!.WasDuplicate);

        var summary = await _client.GetFromJsonAsync<CostSummaryDto>("/api/v1/costs/summary");
        Assert.NotNull(summary);
        Assert.Equal(1100m, summary!.TotalEffectiveCost);
        Assert.Equal(2, summary.ByProvider.Count);

        var recs = await _client.GetFromJsonAsync<List<RecommendationDto>>("/api/v1/recommendations?status=Pending");
        Assert.NotNull(recs);
        Assert.Equal(2, recs!.Count);

        var applyResp = await _client.PostAsJsonAsync(
            $"/api/v1/recommendations/{recs[0].Id}/apply",
            new ApplyRecommendationRequest("finops-lead@finopscore.io"));
        applyResp.EnsureSuccessStatusCode();
        var applied = await applyResp.Content.ReadFromJsonAsync<RecommendationDto>();
        Assert.Equal("Applied", applied!.Status);
        Assert.Equal("finops-lead@finopscore.io", applied.AppliedBy);

        var budgets = await _client.GetFromJsonAsync<BudgetsOverviewDto>("/api/v1/budgets?year=2026&month=12");
        Assert.NotNull(budgets);
        Assert.Contains(budgets!.Budgets, b => b.CostCenterCode == "CC-PLATFORM" && b.GovernanceStatus == "Breach");
        Assert.NotEmpty(budgets.Alerts);

        var csvResp = await _client.GetAsync("/api/v1/costs/export/csv");
        csvResp.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", csvResp.Content.Headers.ContentType?.MediaType);
        var exportedCsv = await csvResp.Content.ReadAsStringAsync();
        Assert.Contains("worker-999", exportedCsv);

        var healthResp = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        var metricsResp = await _client.GetAsync("/metrics");
        Assert.Equal(HttpStatusCode.OK, metricsResp.StatusCode);
    }

    [Fact]
    public async Task Import_InvalidRequest_ReturnsProblemDetails400()
    {
        var resp = await _client.PostAsJsonAsync("/api/v1/billing/import", new BillingImportRequest("", null, null));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task ImportFile_MultipartStream_Over10kRows_SucceedsAndIsIdempotent()
    {
        const int rowCount = 10005;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached");
        for (var i = 0; i < rowCount; i++)
        {
            sb.AppendLine($"GCP,gcp-stream-01,gcp-stream,CC-STREAM,Streaming Ops,2026-12-01,2026-12-31,Compute Engine,Compute,vm-stream-{i},worker-{i},e2-medium,us-central1,1,Hours,0.50,0.40,USD,50.0,true");
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("stream-batch-10k"), "idempotencyKey");
        form.Add(new ByteArrayContent(bytes), "file", "focus-10k.csv");

        var resp = await _client.PostAsync("/api/v1/billing/import-file", form);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<BillingImportResult>();

        Assert.NotNull(result);
        Assert.False(result!.WasDuplicate);
        Assert.Equal(rowCount, result.RecordsImported);

        using var dupForm = new MultipartFormDataContent();
        dupForm.Add(new StringContent("stream-batch-10k"), "idempotencyKey");
        dupForm.Add(new ByteArrayContent(bytes), "file", "focus-10k.csv");

        var dupResp = await _client.PostAsync("/api/v1/billing/import-file", dupForm);
        dupResp.EnsureSuccessStatusCode();
        var dupResult = await dupResp.Content.ReadFromJsonAsync<BillingImportResult>();

        Assert.True(dupResult!.WasDuplicate);
    }

    [Fact]
    public async Task Import_MultiCurrency_NormalizesToUsd()
    {
        const string csv = """
            ProviderName,SubAccountId,SubAccountName,CostCenterCode,CostCenterName,BillingPeriodStart,BillingPeriodEnd,ServiceName,ServiceCategory,ResourceId,ResourceName,ResourceType,RegionName,ConsumedQuantity,ConsumedUnit,BilledCost,EffectiveCost,BillingCurrency,AvgCpuUtilizationPct,IsAttached
            AWS,acc-eu-1,aws-eu,CC-EMEA,EMEA Ops,2026-12-01,2026-12-31,Amazon EC2,Compute,i-eu-1,eu-node-1,m6i.large,eu-west-1,100,Hours,100.00,100.00,EUR,45.0,true
            Azure,acc-mx-1,az-mx,CC-EMEA,EMEA Ops,2026-12-01,2026-12-31,Azure Storage,Storage,st-mx-1,mx-blob-1,Standard_LRS,mexicocentral,100,GB-Month,1000.00,1000.00,MXN,,true
            GCP,acc-uk-1,gcp-uk,CC-EMEA,EMEA Ops,2026-12-01,2026-12-31,Cloud SQL,Databases,db-uk-1,uk-sql-1,db-custom-2,europe-west2,100,Hours,100.00,100.00,GBP,30.0,true
            """;

        var resp = await _client.PostAsJsonAsync("/api/v1/billing/import", new BillingImportRequest("fx-batch-001", csv, null));
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<BillingImportResult>();

        Assert.NotNull(result);
        // 100*1.085 + 1000*0.05 + 100*1.27 = 108.50 + 50.00 + 127.00 = 285.50 USD
        Assert.Equal(285.5000m, result!.TotalBilledCost);
    }
}
